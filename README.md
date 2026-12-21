# Intelligent Inventory Dashboard

Keyloop Scenario B · Supply

A dashboard for dealership managers to:

- filter stock by make, model and age,
- find vehicles held for **more than 90 days**, and the ones that will be within 14 days,
- see what aging stock costs per day and how much margin is left,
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
3. **Propose** the suggested action, or a promotion with a note. It appears in the **Proposed** tab and in the vehicle history.
4. **Switch user** (top right), because the person who proposed an action cannot approve it. **Approve** it, then mark it **done**. Completed actions leave the queue but stay in the history, and a completed wholesale or transfer takes the vehicle out of this dealership's stock.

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
| Vitest (frontend) | API client, forms, filters, action workflow, queue paging, the three pages |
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

## Live demo

<https://lotwise-hub.onrender.com> (hosted on Render)

## Where to start reading the code

| Question | Start here |
| --- | --- |
| How does the API start? | [Program.cs](src/Inventory.Api/Program.cs) |
| How are filters combined? | [VehicleSearchCriteria](src/Inventory.Application/Vehicles/SearchVehicles/VehicleSearchCriteria.cs) |
| When is a vehicle "aging"? | [Aging](src/Inventory.Domain/Vehicles/Aging.cs) |
| What happens when an action is proposed? | [Endpoint](src/Inventory.Api/Endpoints/Actions/CreateActionEndpoint.cs) → [Handler](src/Inventory.Application/Actions/CreateAction/CreateActionCommandHandler.cs) → [VehicleAction](src/Inventory.Domain/Actions/VehicleAction.cs) |
| Which status changes are allowed? | [ActionWorkflow](src/Inventory.Domain/Actions/ActionWorkflow.cs) |
| Which action is suggested, and why? | [ActionRecommender](src/Inventory.Domain/Prioritization/ActionRecommender.cs) → [DealershipInsights](src/Inventory.Application/Vehicles/Insights/DealershipInsights.cs) |
| What happens to the vehicle when an action is done? | [UpdateActionStatusCommandHandler](src/Inventory.Application/Actions/UpdateActionStatus/UpdateActionStatusCommandHandler.cs) |
| How does the UI build the Action Queue? | [actions.tsx](web/src/routes/actions.tsx) → [inventory.api.ts](web/src/features/inventory/api/inventory.api.ts) |

## AI collaboration narrative

I built this project with an AI coding agent. The agent wrote most of the code. I set the direction, questioned the design, removed what was not needed, and checked the result.

**How I directed it**

- I gave it the scenario and fixed constraints first: a standard REST API, Clean Architecture, SOLID, and every external dependency behind an interface.
- I asked it to explain each structural choice before keeping it: generic repository or specific ones, unit of work, full CQRS or a light version, vertical slices or layers. I compared its answers with my own earlier projects and kept the simplest design that fits this problem.
- I worked in small steps (domain rules, then use cases, then API, then UI) and reviewed each step before the next. The git history does not show those steps: the first commit (`0492d88`) holds almost the whole project. I have not rewritten the history to hide that. The changes made after the review below are small commits, one per finding, each with its tests.

**Where I pushed back**

| The agent produced | What I decided |
| --- | --- |
| Extra database adapters "for flexibility" | Removed. One interface and one implementation; a second database is a change in one project if it is ever needed. |
| A fake backend inside the browser (over 1,000 lines) so the UI could run alone | Removed. The UI always calls the real API. Fake responses exist only in tests, as small stubs. |
| A marker interface and a handler type that nothing used | Removed. |
| Several migrations for a database that had never been released | Squashed into one initial migration. |
| Components of several hundred lines, duplicate controls and mixed wording in the UI | Split into small files; one name per concept; duplicate controls removed. |

**Business logic the agent got wrong**

The first version passed all its tests and still had wrong business rules. A review of the code and the live demo found them. Each one is now fixed in its own commit, and a test fails if it comes back.

| What the first version did | Why it was wrong | The test that now stops it |
| --- | --- | --- |
| Marking a wholesale or transfer **done** changed nothing on the vehicle. | The car stayed in stock and came back as "needs action" with the same suggestion. | `Completing_a_wholesale_removes_the_vehicle_from_stock_and_from_the_aging_count`, `Completing_a_transfer_moves_the_vehicle_to_the_target_dealership_with_its_age` |
| Suggested a transfer of all three aging Mazda CX-5s to the same dealership. | That dealership had about 51 days of supply. Three more units would take it to 90, so the advantage would be gone. | `Three_aging_units_of_one_model_are_not_all_sent_to_the_same_dealership` |
| Suggested wholesale when holding cost **to date** reached the gross margin. | It only looks back. With a 7 to 14% markup it could also never be reached before the 180-day rule, so it was dead code. The rule now asks how many days the margin still left lasts at the daily cost. | `Wholesale_when_the_margin_left_is_gone_within_30_days_at_the_daily_cost` |
| Counted only floorplan interest as the cost of holding a car. | Interest is the small part: about $7 a day on a Mazda CX-5, against about $20 a day of price erosion. "Days of margin left" came out at 371 and made aging stock look harmless; with both it is 94. | `Daily_cost_is_interest_plus_the_price_erosion_read_from_the_price_ladder`, `The_daily_cost_counts_price_erosion_so_the_rule_can_fire_long_before_interest_alone_would` |
| Gave priority points to vehicles that were not aging. | A 46-day car scored 34 and a 115-day aging car 35. | `Every_aging_vehicle_outranks_every_vehicle_that_is_not_aging` |

Two of the fixes were also wrong in their first form, and were corrected before any code was written:

- The first idea for a completed wholesale was to mark the vehicle `sold`. That would have counted an auction as a retail sale and made a slow model look fast in days of supply. It is a separate status, checked by `A_wholesaled_vehicle_is_not_counted_as_a_retail_sale_in_the_model_statistics`.
- The first idea for transfer capacity counted only transfers that were already proposed. Before anyone proposes one, each of the three cars would still see room for itself. The suggestions are now worked out together, oldest vehicle first.

**How I verified its work**

- The build treats warnings as errors.
- 202 backend tests: unit tests for the domain rules, integration tests against a real SQLite database (including two users acting at once), and architecture tests that fail if a layer depends on the wrong project.
- 38 UI tests with stubbed HTTP responses, and 4 end-to-end tests that run a real browser against the real API.
- A CI pipeline runs all of this on every push, then builds the container images.
- I read every change before accepting it and ran the application by hand for the main workflow.

**What I learned**

The agent is fast, but it tends to build more than the task needs. Most of my effort went into keeping the solution small and into proving that it works, not into writing code.

Passing tests were not enough. The agent wrote the rules and the tests for them, so the tests agreed with the rules even where the rules were wrong for a dealership. Those errors only showed up when the result was read as a manager would read it: three cars sent to one lot, a wholesale that never left stock. The business rules need a review by someone who knows the domain, not only a green build.
