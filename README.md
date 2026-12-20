# Intelligent Inventory Dashboard

Keyloop Scenario B · Supply

A dashboard for dealership managers to:

- filter stock by make, model and age,
- find vehicles held for **more than 90 days**,
- record and track the next action for each vehicle.

The .NET API is the main implementation. The React dashboard uses the same API and database.

📄 [System design](docs/system-design.md) · 🧪 [Example requests](src/Inventory.Api/Inventory.Api.http) · 🖥️ [Frontend guide](web/README.md)

## Quick start (Docker)

Requires Docker. From the repository root:

```sh
docker compose up --build
```

| What | URL |
| --- | --- |
| Dashboard | http://localhost:3000 |
| Swagger (API docs) | http://localhost:8080/swagger |
| Health check | http://localhost:8080/health |

The API creates and seeds the database on first start. Data is kept in a Docker volume between restarts.

- Stop: `docker compose down`
- Stop **and delete all data**: `docker compose down -v`

## Try it in 4 steps

1. Choose a dealership, open **Inventory** and filter by make or model.
2. Go to **Action Queue → Needs action**, pick a vehicle and check why it is prioritised.
3. **Propose** a promotion with a note. It appears in the **Proposed** tab and in the vehicle history.
4. **Approve** it, then mark it **done**. Completed actions leave the queue but stay in the history.

> Aging rule: day 90 is normal, day 91 is aging. Age is counted in calendar days in the dealership's time zone.

## Run locally (without Docker)

Requires .NET SDK 11 and Node.js 24 or newer.

**Terminal 1 – API** (from the repository root):

```sh
dotnet build Inventory.slnx -c Release
dotnet run --project src/Inventory.Api -c Release --no-build
```

Swagger: http://localhost:5201/swagger

**Terminal 2 – Dashboard:**

```sh
cd web
npm ci
npm run dev
```

Dashboard: http://localhost:5173 (API calls are forwarded to port 5201).

### Using a separate database

To keep a separate demo database, pass another file name:

```sh
dotnet run --project src/Inventory.Api -- --ConnectionStrings:Inventory="Data Source=demo.db"
```

## Run the tests

```sh
dotnet test Inventory.slnx -c Release
cd web
npm test
npm run lint
npm run build
npx playwright install chromium   # first time only
npm run test:e2e
```

| Test suite | Covers |
| --- | --- |
| Unit tests | Domain rules and use-case handlers |
| Architecture tests | Projects only depend in the allowed direction |
| Integration tests | Real HTTP calls against SQLite |
| Vitest (frontend) | API client, forms, action workflow, queue paging, the three pages |
| Playwright (end-to-end) | Real browser against the real API: overview, inventory filters, propose → approve → done |

## CI/CD

One GitHub Actions workflow, [ci.yml](.github/workflows/ci.yml):

| Stage | Runs on | What it does |
| --- | --- | --- |
| `build-test` | every push and pull request | Builds the API with warnings as errors, runs all .NET tests, checks migrations match the model |
| `frontend` | every push and pull request | Lint, typecheck, Vitest, production build |
| `e2e` | every push and pull request | Playwright in a real browser against the real API |
| `docker` | after the three jobs above pass | Builds both images; on `main` and version tags it also publishes them to GitHub Container Registry |
| `release` | tags like `v1.0.0` | Creates a GitHub release with generated notes |

Published images are `ghcr.io/<owner>/<repo>-api` and `ghcr.io/<owner>/<repo>-web`, tagged `latest`, the commit SHA, and the version for tagged releases.

## Deploy to Render

[render.yaml](render.yaml) describes one free web service built from [deploy/render.Dockerfile](deploy/render.Dockerfile): the API and the built dashboard in a single container, so there is one URL and no CORS setup.

1. In Render, choose **New → Blueprint** and pick this repository.
2. Apply the blueprint. Every push to `main` then redeploys.

The SQLite file is not on a persistent disk there, so the demo data is seeded again on every deploy or restart.

## Where to start reading the code

| Question | Start here |
| --- | --- |
| How does the API start? | [Program.cs](src/Inventory.Api/Program.cs) |
| How are filters combined? | [VehicleSearchCriteria](src/Inventory.Application/Vehicles/SearchVehicles/VehicleSearchCriteria.cs) |
| When is a vehicle "aging"? | [Aging](src/Inventory.Domain/Vehicles/Aging.cs) |
| What happens when an action is proposed? | [Endpoint](src/Inventory.Api/Endpoints/Actions/CreateActionEndpoint.cs) → [Handler](src/Inventory.Application/Actions/CreateAction/CreateActionCommandHandler.cs) → [VehicleAction](src/Inventory.Domain/Actions/VehicleAction.cs) |
| Which status changes are allowed? | [ActionWorkflow](src/Inventory.Domain/Actions/ActionWorkflow.cs) |
| How does the UI build the Action Queue? | [actions.tsx](web/src/routes/actions.tsx) → [inventory.api.ts](web/src/features/inventory/api/inventory.api.ts) |

## AI collaboration narrative

I built this project with an AI coding agent. The agent wrote most of the code. I set the direction, questioned the design, removed what was not needed, and checked the result.

**How I directed it**

- I gave it the scenario and fixed constraints first: a standard REST API, Clean Architecture, SOLID, and every external dependency behind an interface.
- I asked it to explain each structural choice before keeping it: generic repository or specific ones, unit of work, full CQRS or a light version, vertical slices or layers. I compared its answers with my own earlier projects and kept the simplest design that fits this problem.
- I worked in small steps (domain rules, then use cases, then API, then UI) and reviewed each step before the next.

**Where I pushed back**

| The agent produced | What I decided |
| --- | --- |
| Extra database adapters "for flexibility" | Removed. One interface and one implementation; a second database is a change in one project if it is ever needed. |
| A fake backend inside the browser (over 1,000 lines) so the UI could run alone | Removed. The UI always calls the real API. Fake responses exist only in tests, as small stubs. |
| A marker interface and a handler type that nothing used | Removed. |
| Several migrations for a database that had never been released | Squashed into one initial migration. |
| Components of several hundred lines, duplicate controls and mixed wording in the UI | Split into small files; one name per concept; duplicate controls removed. |

**How I verified its work**

- The build treats warnings as errors.
- 155 backend tests: unit tests for the domain rules, integration tests against a real SQLite database (including two users acting at once), and architecture tests that fail if a layer depends on the wrong project.
- 27 UI tests with stubbed HTTP responses, and 4 end-to-end tests that run a real browser against the real API.
- A CI pipeline runs all of this on every push, then builds the container images.
- I read every change before accepting it and ran the application by hand for the main workflow.

**What I learned**

The agent is fast, but it tends to build more than the task needs. Most of my effort went into keeping the solution small and into proving that it works, not into writing code.
