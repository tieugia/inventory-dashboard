import { expect, test, type Page } from '@playwright/test';

test.describe('inventory filters', () => {
    test('the 90+ day bucket shows only aging vehicles and is kept in the URL', async ({ page }) => {
        await page.goto('/inventory');
        const rows = page.locator('tbody tr');
        await expect(rows.first()).toBeVisible();

        await page.getByRole('button', { name: '90+d' }).click();

        await expect(page).toHaveURL(/ageBucket=90%2B/);
        await expect(rows.first()).toBeVisible();
        const rowCount = await rows.count();
        await expect(rows.getByText('Aging', { exact: true })).toHaveCount(rowCount);
    });

    test('filtering by make narrows the list to that make', async ({ page }) => {
        await page.goto('/inventory');
        const rows = page.locator('tbody tr');
        await expect(rows.first()).toBeVisible();
        const vehicleNames = rows.locator('td:nth-child(2) span.font-semibold.text-foreground');
        const totalBefore = await unitCount(page);

        // Use whatever make the first seeded vehicle has, so the test does not depend on the demo catalog.
        const firstVehicleName = await vehicleNames.first().innerText();
        const make = firstVehicleName.split(' ')[0] ?? '';
        await page.getByLabel('Filter by make').selectOption(make);

        await expect(page).toHaveURL(new RegExp(`make=${make}`));
        await expect.poll(() => unitCount(page)).toBeLessThan(totalBefore);
        const names = await vehicleNames.allInnerTexts();
        expect(names.length).toBeGreaterThan(0);
        for (const name of names) expect(name.startsWith(make)).toBe(true);
    });
});

async function unitCount(page: Page) {
    const badge = await page.getByText(/^[\d,]+ units$/).innerText();
    return Number(badge.replace(/[^\d]/g, ''));
}
