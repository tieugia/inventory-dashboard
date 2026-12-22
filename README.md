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

I built this project with an AI coding agent. The agent wrote most of the code. Writing code was not the hard part: the hard part was saying what the business needs and proving the result is right. I set the direction, questioned the design, removed what was not needed, and checked the result.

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

A check counts only when it runs automatically and its expected answer was confirmed by someone who knows the dealership. Everything else — including an AI saying "I reviewed it, it is fine" — is a hypothesis.

- The build treats warnings as errors.
- 235 backend tests: unit tests for the domain rules, integration tests against a real SQLite database (including two users acting at once), and architecture tests that fail if a layer depends on the wrong project.
- 40 UI tests with stubbed HTTP responses, and 4 end-to-end tests that run a real browser against the real API.
- A CI pipeline runs all of this on every push, then builds the container images.
- I read every change before accepting it and ran the application by hand for the main workflow.

An AI can produce a hypothesis ("this formula is missing the falling price") or a check that runs; it cannot give the verdict. A review by another AI, even a different model, is also a source of hypotheses: it can miss what the first one missed. The verdict rests on a test whose expected answer came from someone who knows the domain.

**What is still an estimate**

The price-erosion rate behind every money figure — 1% of the list price every 15 days — is an assumption taken from the price ladder; no one from a dealership has confirmed it. So $27.39 a day, 94 days for the Mazda and 64 days for the aging stock are estimates, not confirmed answers. The rules that do not depend on it — a completed wholesale leaves stock, no lot goes over capacity, duplicate events do not add cars — hold whatever the rate is.

The next step is a sensitivity check. At 0.5% and 2% per 15 days the Mazda is still far from the 30-day wholesale rule ($17.20 a day and about 151 days; $47.79 a day and about 54 days); running all 62 cars will show which suggestions flip. Confirming the rate with a dealership manager is what would turn the estimate into a confirmed answer.

**What I learned**

The agent is fast, but it tends to build more than the task needs. Most of my effort went into keeping the solution small and into proving that it works, not into writing code.

Passing tests were not enough. The agent wrote the rules and the tests for them, so the tests agreed with the rules even where the rules were wrong for a dealership. Those errors only showed up when the result was read as a manager would read it: three cars sent to one lot, a wholesale that never left stock. The business rules need a review by someone who knows the domain, not only a green build — and so do the numbers the tests compare against.

## How I work with an AI agent

The working rule: the agent produces hypotheses or runnable checks, never a verdict. A check counts only when it runs automatically and compares against an answer that someone who knows the domain has confirmed.

### 1. Write the answer before the code

For each slice of the product, the answer is prepared first:

- a worked example with real numbers: "Mazda CX-5, cost $26,890, list $30,590, 157 days in stock → $27.39 a day, 94 days of margin left, suggest price reduction";
- invariants: things that must never happen ("a wholesaled vehicle is not in stock anymore");
- acceptance criteria in Given/When/Then form.

A separate agent, `ac-critic`, lists the edge cases nobody remembers to ask: a dealership in another time zone, the same event sent twice, two managers editing at once, and several cars added together (that last question is what caught the "three cars to one lot" error). Its output is a list of questions for a person to answer, not a verdict — so there is nothing for it to rubber-stamp.

I take the worked example (the Mazda sheet) to someone who works in the domain and ask open questions: "What is missing? Which number looks wrong? What would you do with this car?" — not "Is 1% correct?". Asking about a concrete example is how the expert finds the missing item, the most dangerous class of error: the first version left out price erosion.

When there is no expert (for example, an assignment done alone):

- record the assumption as an assumption;
- keep the number in configuration so it is easy to change;
- run the sensitivity analysis (see below);
- label it "estimate" on the screen.

### 2. Build and self-check

- A thin end-to-end path (walking skeleton: UI → API → database) runs from the start, so every slice is added to a real system; per-piece green does not hide a system that does not fit together.
- One slice per short session. Long sessions make the agent forget and mix up context; at the end of a session the state is written to a handover file for the next one.
- A `Stop` hook: whenever the agent tries to finish, the whole test suite, invariants and anti-cheating checks run. If anything is red, the turn cannot end.

### 3. Read the evidence (human gate)

The human does not read everything; review is by risk.

A person must read:

- the code of the money core (such as `Aging.cs`); the architecture keeps it small and readable;
- every change in the money-core tests and worked examples, because that is where an agent most easily "edits the answer to match";
- a walk through the screens against a checklist written beforehand from a confirmed worked example: "Overview must show 62 cars, $2,000 a day, 64 days."

Numbers in the checklist come from the confirmed worked example, never from the system itself — otherwise the check only confirms the system agrees with itself. The rest (simple UI, helper code) is left to machines.

### 4. Ship and monitor

Besides technical health (errors, latency, uptime), watch business plausibility:

- the wholesale rule not firing for a whole month is suspicious;
- aging counts jumping at midnight suggests a time-zone bug.

The initial alert thresholds are guesses: a small dealership may legitimately never trigger a rule. Tune them with real data.

### 5. When a bug escapes

Do not only fix that instance: ask "what class of bug is this, and how do we block the class?". The "wholesale stays in stock" bug needed more than a test for wholesale: the general invariant "every action marked Done changes the vehicle accordingly" now covers price cuts, transfers and wholesale. This reduces recurrence but does not guarantee 100%: the same class can return in a new form.

### The automated checks

Each layer catches a different class of error; no single layer is enough.

| Layer | What it is | What it catches / limit |
| --- | --- | --- |
| Worked examples | Cases with a concrete answer, such as the Mazda | Wrong numbers. Valid only when the answer is right. |
| System invariants | "No lot exceeds capacity", "a sold vehicle is not in stock" | Combined-effect errors (the old errors 2 and 3): each piece is right alone, the sum is wrong. Run over time (transfers accumulate across days) and on randomly generated scenarios, not only demo data. |
| Anti-weakening checks | CI flags skipped tests, fewer assertions, blanket `try/catch` | Easy cheats. Does not catch the most common one: changing the expected answer to match output (code returns 371, `Assert.Equal(371, ...)`); assertion count is unchanged and nothing is skipped — which is why the held-out set exists. |
| Mutation testing (Stryker.NET) | Deliberately breaks code (`>` to `>=`, `+` to `-`) and checks that a test fails | Measures whether tests are sensitive, not whether they are right: a test asserting the wrong 371 still catches every mutant, so the 371-day bug slips through. |
| Property tests | A property over thousands of random inputs, e.g. "daily cost is always greater than daily interest" | The buggy interest-only version violates it. The property itself can be wrong: "days of margin left never rises as a car ages" fails under a price cut, because lower price means less erosion. |
| Fitness tests | Architecture tests, e.g. "the business-rules project must not depend on the database" | An agent taking shortcuts that break the structure. |
| Contract tests | How data arrives from other systems | Duplicate events (duplicate cars) or wrong order (sale before receipt). |

### Held-out examples

The idea is a sealed exam: public worked examples are for learning, the real exam is a different set the student has never seen. The agent sees the public examples and can "memorise" them; the held-out set is examples it cannot see, so it cannot make the code fit them.

"Hidden" means the agent cannot read them, not that it is told not to.

1. **Outside the agent's reach.** An agent that can run commands can read anything its account can read. It usually has `gh` with access to CI results, so the held-out set must run in a separate repo or pipeline that the agent's token cannot access.
2. **Results do not leak the answer.** The agent sees only "pass / fail", never `Expected 94, actual 371`; the reviewer sees full details where the agent cannot.
3. **Bounded runs.** Run only when preparing to merge; unlimited attempts let an agent probe the answers.
4. **Humans do not leak either:** do not paste held-out examples into prompts, issues or PR descriptions.

Need two kinds:

- same situation, different numbers (e.g. a Toyota with other values): catches memorising the Mazda;
- different situations (5 cars of one model at 3 lots; a car price-cut twice): catches combined errors.

They have a shelf life: each run leaks at most a little, and over time changes that make the held-out set pass are kept in the code, so the code gradually fits the set even if the agent remembers nothing. Rotate the examples periodically, like a new exam each year.

### Sensitivity analysis

Question: if the 1%/15-day rate is wrong, how much do the outcomes change?

Method: pick a plausible range (0.5%–2% per 15 days); run the system at both ends together with combinations of the other parameters (e.g. high erosion with high interest — parameters interact, so changing one at a time can miss it); see which vehicles' recommendation flips.

For the Mazda:

| Erosion | Cost per day | Days of margin left |
| --- | --- | --- |
| 0.5% / 15 days | $7 + $10.20 = $17.20 | about 151 days |
| 1% / 15 days (current) | $7 + $20.39 = $27.39 | 94 days |
| 2% / 15 days | $7 + $40.79 = $47.79 | about 54 days |

At all three levels the Mazda is still far from the 30-day wholesale rule. This is a hand calculation for one car; running all 62 cars is what shows which vehicles flip.

Reading the result:

- no vehicle flips: the exact rate matters little;
- a few flip: their recommendations are near the decision line — mark them "uncertain" and let the manager decide; do not add a per-model rate just for those cars, since next week other cars will drift near the line;
- flips cluster in one model: that model may need its own rate; ask the expert about that model.

What it cannot do: it does not find a missing term. If the formula forgets price erosion entirely (old error 1), varying the interest rate will not reveal it. It answers "does the rate matter", not "is the formula complete" — the second needs a domain expert.

### Risks specific to working with AI

| Risk | What happens | Guard |
| --- | --- | --- |
| Invented packages (slopsquatting) | The agent suggests a library that does not exist; attackers register names AI tends to invent | Lockfile; verify the package exists and is reputable; a person approves every new dependency |
| Context rot | In a long session the agent forgets the original request and mixes things up | Short sessions, one slice each, handover file |
| Several agents at once | Two agents touch the same file, or their code does not join | One worktree per agent, merge one at a time, rerun all tests after each merge |
| Agent runs commands | It may delete data or call a real system | Sandbox, allow-list of commands, never production credentials |
| The configuration is code too | Instructions, agents and hooks must be maintained and age over time | Keep it thin: one short guide and 2–3 agents; the real checks live in tests and CI, so they move with any tool |

### How much to apply

| Part of the software | Level |
| --- | --- |
| Money/risk core (daily cost, wholesale suggestions, approving actions) | Full: confirmed worked examples, invariants, held-out set, mutation testing, a person reads the code |
| Ordinary business logic (search, list filters) | Worked examples, invariants, Stop hook |
| Simple UI, short exercise | Worked examples, Stop hook, person walks the screens |

Applying everything to everything costs time without adding much.

### Where to start

In order of value for the effort:

1. Run the sensitivity analysis for 1%/15 days on the dashboard repo — can be done now without anyone; result is the list of vehicles whose recommendation flips.
2. Take the Mazda sheet to a dealership person and ask open questions ("What is missing? Which number looks wrong? What would you do with this car?"). This is the highest-value step, because the foundation of every money number has not been confirmed.
3. Then build the heavier checks for the money core: held-out set, mutation testing, invariants over randomly generated scenarios.
