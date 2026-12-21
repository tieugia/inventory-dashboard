import { expect, test } from '@playwright/test';

test('overview answers the four stock questions and leads to the vehicles behind them', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByRole('heading', { name: 'Inventory overview' })).toBeVisible();
    await expect(page.getByText('Aging after 90d')).toBeVisible();
    await expect(page.getByRole('heading', { name: /How old is the stock\?/ })).toBeVisible();
    await expect(page.getByRole('heading', { name: /Is the aging stock being acted on\?/ })).toBeVisible();

    await expect(page.getByRole('heading', { name: /Which models hold the aging stock\?/ })).toBeVisible();

    // The aging band opens the inventory filtered to those vehicles.
    await page.getByRole('button', { name: /Over 90 days/ }).click();
    await expect(page).toHaveURL(/\/inventory\?.*ageBucket=90/);
    await expect(page.getByRole('heading', { name: 'Vehicle inventory' })).toBeVisible();

    // The aging cost block leads to the work list.
    await page.goto('/');
    await page.getByRole('link', { name: /Review these vehicles|Open the action queue/ }).click();
    await expect(page.getByRole('heading', { name: 'Action Queue' })).toBeVisible();
});
