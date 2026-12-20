import { defineConfig, devices } from '@playwright/test';

// End-to-end tests drive the real React app against the real .NET API.
// Both run on their own ports so they never clash with a dev session.
const API_URL = 'http://localhost:5301';
const WEB_URL = 'http://localhost:5273';

export default defineConfig({
    testDir: './e2e',
    testMatch: '**/*.e2e.ts',
    // The tests share one database and change it, so they run one at a time.
    workers: 1,
    forbidOnly: Boolean(process.env.CI),
    retries: process.env.CI ? 1 : 0,
    reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
    use: {
        baseURL: WEB_URL,
        trace: 'retain-on-failure',
    },
    projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
    webServer: [
        {
            name: 'API',
            command: `dotnet run --project ../src/Inventory.Api -c Release --no-launch-profile --urls ${API_URL}`,
            url: `${API_URL}/health`,
            // In-memory SQLite: every run starts from freshly seeded demo data and leaves no file behind.
            env: { ConnectionStrings__Inventory: 'Data Source=inventory-e2e;Mode=Memory;Cache=Shared' },
            reuseExistingServer: false,
            timeout: 180_000,
        },
        {
            name: 'Web',
            command: 'npm run dev -- --port 5273 --strictPort',
            url: WEB_URL,
            env: { API_PROXY_TARGET: API_URL },
            reuseExistingServer: false,
        },
    ],
});
