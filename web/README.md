# Inventory Dashboard · Frontend (`web/`)

React dashboard for the Inventory API in [`src/Inventory.Api`](../src/Inventory.Api). It always talks to the real API; there is no fake backend.

## Run

Requires Node.js 24 or newer, and the API running on http://localhost:5201 (see the [root README](../README.md)).

```sh
cd web
npm ci
npm run dev
```

Dashboard: http://localhost:5173. Vite forwards `/api/*` to the API, so no CORS setup is needed. To point at another API, copy `.env.example` to `.env.local` and change `API_PROXY_TARGET`.

## Scripts

| Command             | What it does                        |
| ------------------- | ----------------------------------- |
| `npm run dev`       | Start the dev server                |
| `npm test`          | Run the Vitest suite                |
| `npm run test:e2e`  | Run the end-to-end tests (real API) |
| `npm run lint`      | Run ESLint                          |
| `npm run typecheck` | Run the TypeScript check            |
| `npm run build`     | Typecheck and build into `dist/`    |
| `npm run format`    | Format the code with Prettier       |

## Folder structure

```text
web/src/
├── routes/          # Pages (TanStack Router, one file per page)
│   ├── __root.tsx   # Layout, error page, 404
│   ├── index.tsx    # Overview: KPIs, age chart, top aging stock
│   ├── inventory.tsx# Inventory list with filters and sorting in the URL
│   └── actions.tsx  # Action Queue: Needs action / Proposed / Approved
├── features/        # One folder per business area, each split into:
│   ├── dealerships/ #   api/   – API calls and React Query hooks
│   ├── inventory/   #   model/ – Zod schemas, types, constants
│   └── actions/     #   ui/    – components
├── widgets/layout/  # App shell: sidebar, header, user switcher, theme toggle
├── shared/
│   ├── api/         # HTTP client, error parsing, query keys
│   ├── config/      # Environment settings
│   ├── lib/         # Small helpers (formatting, class names, storage)
│   ├── state/       # App-wide state: current user, dealership, theme
│   └── ui/          # Reusable UI components (button, dialog, select, ...)
├── app/             # Providers and React Query client
├── styles/          # Tailwind theme (light and dark)
└── test/            # Test setup, fixtures, API stubs and page tests (test/pages/)
```

## How it talks to the API

- All requests go through [`http-client.ts`](src/shared/api/http-client.ts). It adds the `X-User` and `X-Request-Id` headers, checks each response against a Zod schema, and turns error responses into an `ApiError`.
- Changing an action's status sends `If-Match` with the version the screen last saw. If someone else changed it first, the API answers `412`; the UI shows a warning and reloads the latest version.
- Age filters only apply to vehicles in stock, so the UI disables them and leaves them out of the request for other statuses.

## Tests

Tests do not need the API. Each test declares the responses it expects with `server.use(...)` from [`test/server.ts`](src/test/server.ts), using sample data from [`test/fixtures.ts`](src/test/fixtures.ts).

### End-to-end tests

`npm run test:e2e` runs [Playwright](playwright.config.ts) tests from [`e2e/`](e2e) in a real browser against the real API. Nothing is faked here. Playwright starts the API (port 5301, in-memory database with fresh demo data) and the dashboard (port 5273) by itself, so it needs the .NET SDK. Run `npx playwright install chromium` once before the first run.

## Main libraries

React 19, TypeScript, Vite, TanStack Router and Query, React Hook Form with Zod, Tailwind CSS, Radix UI, Recharts, Vitest with Testing Library.
