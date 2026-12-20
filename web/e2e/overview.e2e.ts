import { expect, test } from '@playwright/test';

test('overview shows the dealership summary and links to the aging stock', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByRole('heading', { name: 'Inventory overview' })).toBeVisible();
    await expect(page.getByText('Aging after 90d')).toBeVisible();

    // The priority table lists real aging vehicles from the seeded database.
    const rows = page.locator('tbody tr');
    await expect(rows.first()).toBeVisible();
    await expect(rows.first().getByText('Aging', { exact: true })).toBeVisible();

    await page.getByRole('link', { name: 'View all aging' }).click();

    await expect(page).toHaveURL(/\/inventory\?.*aging=true/);
    await expect(page.getByRole('heading', { name: 'Vehicle inventory' })).toBeVisible();
});
