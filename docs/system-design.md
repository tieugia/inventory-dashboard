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
| Sold and wholesaled vehicles can still be searched but cannot get a new action. | There is nothing left to do with stock that has left. |
| Only aging vehicles get a **priority score**. All other stock scores 0. | A vehicle that needs no action yet must never outrank one that does. |
| The person who proposed an action cannot approve it. | Separation of duties: a second person checks every action before it is carried out. |
| Marking an action **done** changes the vehicle. A price reduction sets the new list price, a wholesale takes the vehicle out of stock, a transfer moves it to the target dealership. | Otherwise a completed wholesale or transfer would come back the next day as "needs action". |

### How the next step is suggested

For each aging vehicle the system suggests one action. The rules are checked in this order:

| # | When | Suggestion |
| --- | --- | --- |
| 1 | Age is at least twice the aging threshold (180 days by default). | **Wholesale** |
| 2 | At today's daily cost, the margin still left is gone within 30 days. | **Wholesale** |
| 3 | The model is slow here (over 90 days of supply, or no sales in 90 days) and another dealership sells it much faster **and has room for it**. | **Transfer** |
| 4 | The price cut needed to sell would leave nothing over cost. | **Wholesale** |
| 5 | Otherwise. | **Price reduction** of 3%, plus 1% for every 15 days past the threshold, up to 10% |

Two points about these rules:

- **They look forward.** Rule 2 divides the margin still left (gross margin minus floorplan interest already paid) by the daily cost of waiting (interest plus price erosion). It is the same number of days the dashboard shows as "days of margin left", so the manager can see why the rule fired. The first version compared interest paid to date with the gross margin, which only looks back and almost never fired.
- **A transfer needs room at the other end.** The receiving dealership must stay **below 90 days of supply** after the unit arrives, and at no more than half the sender's days of supply. Units with an open transfer to that dealership count as already there. Suggestions for one dealership are worked out together, oldest vehicle first, so each suggested transfer leaves less room for the next vehicle of the same model.
- **The numbers are a versioned policy.** The 90 days of supply, the 3% / 1% / 15 days / 10% price ladder, the 30-day horizon and the score weights live in one policy record with a version (`InventoryPolicy`, today `2026-12.1`, the same for every dealership). Each suggestion returns the `policyVersion` it was made with, and an action stores it together with what the system suggested at that moment, so the history can answer which rules were behind a decision. The numbers are written down only in the policy, and every rule takes the dealership's policy as an argument: the suggestion, the priority score, the daily cost (its price erosion uses the same ladder), the texts that explain them and the inventory summary. A test runs a dealership on a different policy and checks that all of these change together. Storing a different policy per dealership is the next step; today every dealership loaded from the database runs on the default.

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

## Technologies and why

**Backend**

| Technology | Used for | Why |
| --- | --- | --- |
| **.NET 11, ASP.NET Core minimal APIs** | The REST API | One small endpoint file per route, next to its use case. Fast, typed, and long-term supported. |
| **EF Core 11 + migrations** | Data access | Mapping of strongly typed IDs and `Money`, optimistic concurrency for the action version, and migrations that CI checks against the model. |
| **SQLite** | The database | Runs with one command and no server, which suits a demo. The limit (one API instance) is under *Known limits*; handlers only see repository interfaces, so a move to PostgreSQL touches one project. |
| **FluentValidation** | Request validation | Rules sit next to each command and run before the handler, so handlers only see valid input. |
| **Scrutor** | Wrapping every handler | Adds validation, logging and metrics around all handlers in one place, without a mediator library. |
| **Serilog** | Structured logs | Request logs with the trace id, one line per request, easy to search. |
| **OpenTelemetry + Prometheus exporter** | Traces and metrics | Vendor-neutral: `/metrics` works today, and any collector can receive OTLP by setting one variable. |
| **OpenAPI + Swagger UI** | API contract | The contract is generated from the code, so it cannot drift from it. |

**Frontend**

| Technology | Used for | Why |
| --- | --- | --- |
| **React 19 + TypeScript + Vite** | The dashboard | Typed components and a fast build. |
| **TanStack Query** | Server data | Caches per dealership and refreshes after every change, so lists and counts never show stale stock. |
| **TanStack Router** | Pages and URL state | Typed routes; filters, tabs and page numbers live in the URL, so a view can be shared and reloaded. |
| **Zod** | Checking API responses | A response that does not match the expected shape fails loudly instead of rendering wrong numbers. |
| **React Hook Form** | The action form | Validation with the same Zod schemas. |
| **Tailwind CSS + Radix UI** | Styling and accessible controls | Dialogs, menus and tabs that work with a keyboard and a screen reader, without a heavy component library. |

**Testing and delivery**

| Technology | Used for | Why |
| --- | --- | --- |
| **xUnit + ASP.NET Core test host** | Unit and integration tests | Integration tests call the real HTTP API against a real SQLite database, including two users acting at once. |
| **NetArchTest** | Architecture tests | The build fails if a layer depends the wrong way. |
| **Vitest + Testing Library + MSW** | UI tests | Components tested as a user uses them, with small stubbed HTTP responses instead of a fake backend. |
| **Playwright** | End-to-end tests | A real browser against the real API for the main workflow. |
| **Docker, GitHub Actions, Render** | Build, CI/CD and the live demo | One `docker compose up` locally; CI builds, tests and publishes both images; Render runs the demo from the same Dockerfile. |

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
   - the person who proposed the action tries to approve it → **422**, code `self_approval_not_allowed`
4. When an action is marked **done**, the vehicle changes in the same database transaction:
   - **price reduction** → the list price becomes the target price
   - **wholesale** → the vehicle gets the status `wholesaled` and leaves stock. This is a separate status from `sold`, so an auction is not counted as a retail sale when days of supply is calculated.
   - **transfer** → the vehicle moves to the target dealership and keeps its stocked-on date. A transfer that was proposed without a target cannot be completed (**422**, code `transfer_target_missing`).
5. After every change, the UI refreshes its cached inventory and action data. The history shows who changed what and when.

## Running in production

| Topic | How it works today |
| --- | --- |
| **Logs** | Serilog writes structured request logs. Every response has an `X-Trace-Id` header to find the matching log lines. |
| **Metrics and traces** | `/metrics` exposes request and action counters (including conflicts). Set `OTEL_EXPORTER_OTLP_ENDPOINT` to send traces and metrics to an OpenTelemetry collector. |
| **Health** | `/health` reports whether the database is reachable. |
| **Database** | SQLite, one file, no separate server. The API applies migrations at startup and seeds demo data only when the database is empty. |
| **Identity** | Demo only: the user name comes from the `X-User` header. |

## How GenAI helped in the design phase

I used an AI coding agent as a design partner before any code was written. The agent produced options and their trade-offs — hypotheses, not verdicts: a choice was accepted only when I could say which requirement it served and what a test would catch if it went wrong. The decisions were mine.

| Design question | What the agent did | What I decided |
| --- | --- | --- |
| Overall structure | Compared simple layers, vertical slices, microservices and Clean Architecture | Clean Architecture with one handler per use case: the rules are small and shared, and the layers are easy to check with architecture tests. |
| Data access | Proposed a generic repository and several database adapters | Small, specific repository interfaces and one EF Core implementation. Less code, and the handler still does not know the database. |
| Commands and queries | Proposed full CQRS with separate models | A light version: separate command and query handlers, one database. |
| Two managers acting at once | Listed options: locks, last write wins, version checks | A version check with `ETag` / `If-Match`, plus a unique index so a vehicle can never have two open actions. |
| Database | Compared SQLite with a server database | SQLite for a demo that runs with one command; the limit is written down below. |

The agent was most useful for listing options and their costs quickly. It was least reliable at stopping: it kept adding layers and abstractions, so each proposal was accepted only after I could say which requirement it served. A design the agent had "reviewed" was not treated as evidence: the evidence for a choice is a test or an architecture rule that fails if the choice is broken.

For each slice, the answer came before the design: a worked example with numbers, invariants that must never happen, and a separate `ac-critic` agent that listed the forgotten edge cases (a dealership in another time zone, the same event sent twice, two managers editing at once, several cars added together) as questions for a person to answer — not a verdict. A thin end-to-end path (walking skeleton) existed from the start, so each slice joined a real system. The full method, the automated checks and the limits of each are in [How I work with an AI agent](../README.md#how-i-work-with-an-ai-agent).

## Rules the first version got wrong

The first version passed all its tests and still had five business rules that were wrong for a dealership: the cost of holding a car, what a completed wholesale or transfer does to the vehicle, how many cars can be sent to one dealership, when wholesale pays, and which cars get a priority score. The agent wrote the rules and the tests for them, so the tests agreed with the rules. The errors showed up only when the result was read as a manager would read it.

The rules described in this document are the corrected ones. What each error was, why it was wrong, and the test that now stops it are listed once, in the [AI collaboration narrative](../README.md#ai-collaboration-narrative) of the README.

## Assumptions

The assignment leaves these points open. This is what the system assumes.

**Age and stock**

- Age is counted from the **stocked-on date**, the day the vehicle arrived at the first dealership in the group. A transfer does not reset it: for a group, a car that moved between two of its lots is still the same aging car.
- Vehicles in transit, demonstrators and loan cars are not modelled. Every vehicle is either in stock, sold or wholesaled.
- New and used vehicles are treated the same. Used stock usually has a shorter threshold (45 to 60 days). The threshold is stored per dealership, so this can be set today, but not per vehicle type.
- The 90-day line matters in practice because floorplan lenders often ask for part of the loan back at fixed ages (for example 90 and 180 days). These repayment dates are not modelled.
- A vehicle is marked as an **older model year** when its model year is earlier than the current calendar year. The real date a new model year goes on sale differs by brand.

**Money**

- **Daily cost** of a vehicle in stock is floorplan interest plus price erosion. Interest is cost price × the dealership's yearly rate ÷ 365 and is really paid. Price erosion is list price × 1% ÷ 15 days: an estimate read from the price ladder the suggestions already use, so the cost and the suggested price cut tell the same story. It is not a depreciation model. Insurance, lot cost and manufacturer floorplan assistance are not included. A vehicle that has left the lot costs nothing.
- **Price erosion counts only for the days ahead.** It is not taken off the margin for days already passed, because the list price has not been cut yet; doing so would count the same loss twice.
- **Hold ordering** marks a model with more than 90 days of supply at this dealership, or no sales in 90 days. It uses the same 90-day line as the transfer rule; a real deployment would set this target per dealership.
- **Days aging with no action** counts from the day a vehicle passed the aging threshold while no action is open on it. An earlier action that was cancelled or completed does not reset the count.
- **Margin** is list price minus cost price. The real sale price is usually lower than the list price, and manufacturer incentives or holdback are not included. "Net margin left" is gross margin minus floorplan interest paid so far, and is an estimate for the same reasons.
- The wholesale rule looks **30 days** ahead. This is a fixed number, not a forecast per model.
- The **wholesale price** is not modelled. The system says when retail no longer pays, not what the auction will pay.

**Demand and transfers**

- **Days of supply** = units in stock ÷ units sold in the last 90 days × 90, per model and dealership. Only retail sales count.
- **Transfers** cost nothing and take no time in the model. The receiving dealership's room is checked, but transport cost and days in transit are not. Only transfers that are already proposed count as on their way; suggestions that other dealerships have not acted on do not.
- "**Aging soon**" means the vehicle crosses its dealership's threshold within 14 days.

**Data**

- "Real time" means every request reads the current data from the database. Stock changes arrive at `POST /api/v1/events`: a `vehicle_received` event adds a vehicle, a `vehicle_sold` event marks it sold and closes its open action with the reason on record. The dealer management system would send these; the demo data is seeded.
- **Events are applied once.** Every event carries an `Idempotency-Key` header. The key is saved in the same transaction as the change, so a retry after a timeout returns the first outcome (`Idempotent-Replayed: true`) instead of adding a second vehicle. The same key with a different body is rejected (422), and a rejected event stores nothing, so it can be corrected and sent again.
- **Action effectiveness** (`GET /dealerships/{id}/action-effectiveness`) reports two things: how often the action a manager logs is the kind the system suggested, and per action type how many were done and the average days from done to the retail sale. It describes what happened and does not prove the action caused the sale. An action is counted at the dealership that holds the vehicle now, so a completed transfer is counted at the store that received it. There is no screen for it yet.

## Known limits and next steps

- **Sorting by priority.** Sorting by stored fields (such as age) is paged in the database. Sorting by computed values (priority, holding cost) scores all matches first. The Action Queue has its own endpoint (`GET /dealerships/{id}/action-queue`): the server scores only the aging vehicles, orders them, counts each stage and returns one page. Scores are still computed per request; for large fleets, precompute them in the database and index them.
- **Single instance.** SQLite suits one API instance. More users writing at once would need a server database such as PostgreSQL.
- **Real authentication.** The `X-User` header is for the demo only: anyone can send any name, so the rule that the proposer cannot approve is only as strong as that header. A real deployment needs verified logins, roles (who may propose, who may approve) and checks that a user can only see their own dealerships.
- **Vehicle changes are not versioned.** Actions use a version check, but a vehicle does not. Two completed actions cannot overlap on one vehicle because it can only have one open action, but an import that edits a vehicle at the same moment could.
- **Events arrive over HTTP, one at a time.** There is no message queue, no batch import and no event for a changed price or a corrected stocked-on date. Events for one vehicle must arrive in order: a sale for a VIN that has not been received is answered with 404 and must be sent again.
- **Trends over time.** The dashboard shows today's stock. A chart of aging stock over time needs a daily snapshot table, which does not exist yet.
- **Transfer cost and wholesale price.** Both are needed to compare a transfer or an auction with a price cut in money, and both are missing (see Assumptions).
