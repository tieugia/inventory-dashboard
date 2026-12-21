# System design · Intelligent Inventory Dashboard

## What the system does

A dealership manager opens the dashboard, picks **one dealership**, and can:

1. **Browse stock** and filter it by make, model and age.
2. **Find aging vehicles**, meaning vehicles held for **more than 90 days**.
3. **Record the next action** for a vehicle (for example, a price promotion) and move it through a simple approval flow.

## Key rules

| Rule | Why |
| --- | --- |
| A vehicle is *aging* from day 91. Day 90 is still normal. | Matches the assessment definition. All seeded dealerships use 90 days. |
| Age is counted in calendar days in the dealership's own time zone. | A vehicle should not change status at someone else's midnight. |
| A vehicle can have **only one open action** at a time. | The next step for a vehicle is never ambiguous. |
| Sold vehicles can still be searched but cannot get a new action. | There is nothing left to do with sold stock. |

## Big picture

```mermaid
flowchart LR
    Manager --> UI["Web dashboard (React)"]
    UI -->|"JSON over HTTP"| API["Inventory.Api"]
    API --> App["Inventory.Application"]
    App --> Domain["Inventory.Domain"]
    App --> Infra["Inventory.Infrastructure"]
    Infra -->|"EF Core"| DB[("SQLite")]
```

The browser never talks to the database. It calls the API, the API runs a use case, and the use case applies business rules before reading or writing data.

### The parts

| Part | What it does |
| --- | --- |
| **Web dashboard** (`web/`) | React + TypeScript UI. TanStack Query caches API responses per dealership and refreshes them after every change. Zod checks that API responses have the expected shape. |
| **Inventory.Api** | HTTP endpoints. Reads the request, calls the matching use case and turns the result into an HTTP response. Also wires everything together at startup and publishes Swagger. |
| **Inventory.Application** | One handler per use case (e.g. *search vehicles*, *create action*). Reads and writes are separate handlers but use the same database. Validation, logging and metrics are added around every handler automatically. |
| **Inventory.Domain** | Pure business rules: vehicle age, priority score, recommendations and allowed action status changes. No database or web code, so it is easy to unit test. |
| **Inventory.Infrastructure** | Everything that touches the outside world: EF Core repositories, migrations, demo data seeding, user identity and metrics. |
| **Inventory.SharedKernel** | Small shared building blocks such as `Money`, `Result` and `Error`. |

Dependencies only point inwards (API → Application → Domain). Architecture tests fail the build if this rule is broken.

### Why this architecture

I compared three other options before choosing Clean Architecture with one folder and one handler per use case.

| Option | Good at | Why not here |
| --- | --- | --- |
| **Simple layers** (controller → service → database) | Quick to start. | Business rules end up mixed with database code, so they are hard to test alone. |
| **Pure vertical slices** | Each feature lives in one place. | The aging, priority and workflow rules are shared by many features, so they would be copied into each slice. |
| **Microservices** | Teams and parts that must scale separately. | Adds network and deployment cost that one small product with one database does not need. |
| **Clean Architecture + slice-style folders** (chosen) | Strict layers, and each use case is still easy to find. | — |

What the choice gives:

- **Rules are easy to test.** The domain has no database or web code, so the aging and workflow rules run as plain unit tests.
- **The database can change.** Handlers only know interfaces. Moving from SQLite to a server database touches one project.
- **The build enforces it.** Architecture tests fail if a layer depends the wrong way.

The idea borrowed from vertical slices is the folder layout: inside each project the folders follow the business (`Actions/CreateAction`, `Vehicles/SearchVehicles`, …), not the framework.

## How a request flows

### 1. Finding aging vehicles

```mermaid
sequenceDiagram
    participant UI as Dashboard
    participant API
    participant App as Search handler
    participant DB as SQLite
    UI->>API: GET /api/v1/dealerships/{id}/vehicles?aging=true
    API->>App: validated filters
    App->>App: combine age filters into a stocked-on date range
    App->>DB: query vehicles + their open actions
    DB-->>App: matching vehicles
    App-->>API: vehicles with priority and holding cost
    API-->>UI: one page of results
```

- All age filters (bucket, min, max, "aging only") are combined into one date range. If they contradict each other, the result is simply an empty page.
- Each aging vehicle gets a **priority score** (stock that is not aging scores 0) and every vehicle an estimated **holding cost**. The detail view explains the score and suggests a next step.

### 2. Recording an action

An action moves through these states:

```mermaid
stateDiagram-v2
    [*] --> Proposed
    Proposed --> Approved
    Proposed --> Cancelled
    Approved --> Done
    Approved --> Cancelled
    Done --> [*]
    Cancelled --> [*]
```

1. The manager sends `POST /api/v1/vehicles/{id}/actions`. The handler checks that the vehicle is eligible and has no other open action.
2. The action and a history event are saved together. A unique index in the database also blocks two open actions on the same vehicle. If two people try at once, the second one gets **HTTP 409 Conflict**.
3. To change status, the client sends `PATCH` with the version it last saw in the `If-Match` header:
   - no `If-Match` → **428 Precondition Required**
   - someone else changed it first → **412 Precondition Failed**, and the UI reloads the latest version
4. After every change, the UI refreshes its cached inventory and action data. The history shows who changed what and when.

## Running in production

| Topic | How it works today |
| --- | --- |
| **Logs** | Serilog writes structured request logs. Every response has an `X-Trace-Id` header to find the matching log lines. |
| **Metrics and traces** | `/metrics` exposes request and action counters (including conflicts). Set `OTEL_EXPORTER_OTLP_ENDPOINT` to send traces and metrics to an OpenTelemetry collector. |
| **Health** | `/health` reports whether the database is reachable. |
| **Database** | SQLite, one file, no separate server. The API applies migrations at startup and seeds demo data only when the database is empty. |
| **Identity** | Demo only: the user name comes from the `X-User` header. |

## How GenAI helped in the design phase

I used an AI coding agent as a design partner before any code was written, and I made the decisions.

| Design question | What the agent did | What I decided |
| --- | --- | --- |
| Overall structure | Compared simple layers, vertical slices, microservices and Clean Architecture | Clean Architecture with one handler per use case: the rules are small and shared, and the layers are easy to check with architecture tests. |
| Data access | Proposed a generic repository and several database adapters | Small, specific repository interfaces and one EF Core implementation. Less code, and the handler still does not know the database. |
| Commands and queries | Proposed full CQRS with separate models | A light version: separate command and query handlers, one database. |
| Two managers acting at once | Listed options: locks, last write wins, version checks | A version check with `ETag` / `If-Match`, plus a unique index so a vehicle can never have two open actions. |
| Database | Compared SQLite with a server database | SQLite for a demo that runs with one command; the limit is written down below. |

The agent was most useful for listing options and their costs quickly. It was least reliable at stopping: it kept adding layers and abstractions, so each proposal was accepted only after I could say which requirement it served.

## Known limits and next steps

- **Sorting by priority.** Sorting by stored fields (such as age) is paged in the database. Sorting by computed values (priority, holding cost) scores all matches first. The Action Queue loads vehicles in pages of 100 and sorts them in the browser, which is fine for demo-sized data. For large fleets, precompute scores in the database and index them.
- **Single instance.** SQLite suits one API instance. More users writing at once would need a server database such as PostgreSQL.
- **Real authentication.** A real deployment needs verified logins and checks that a user can only see their own dealerships.
