import { expect, test } from '@playwright/test';

test('an aging vehicle goes from needs action to proposed, approved and done', async ({ page }) => {
    await page.goto('/actions?tab=needs_action');

    // Step 1: open the first unworked aging vehicle and propose the recommended action.
    await page.getByRole('button', { name: 'Review & propose' }).first().click();
    const sheet = page.getByRole('dialog');
    await expect(sheet).toBeVisible();
    const version = sheet.getByTitle('Revision number to prevent conflicting edits');
    const vin = await sheet
        .getByText(/^[A-Z0-9]{17}$/)
        .first()
        .innerText();

    await sheet.getByRole('button', { name: 'Propose recommended' }).click();
    await expect(sheet.getByText('Open action', { exact: true })).toBeVisible();
    await expect(version).toHaveText('v1');

    // Step 2: the proposer cannot approve their own action, so a second manager does it.
    await expect(sheet.getByRole('button', { name: 'Approve', exact: true }).first()).toBeDisabled();
    await page.getByRole('button', { name: 'Close drawer' }).click();
    await page.getByRole('button', { name: /lan\.nguyen/ }).click();
    await page.getByRole('button', { name: /minh\.tran/ }).click();

    await page.getByRole('tab', { name: /Proposed/ }).click();
    await page.locator('div.cursor-pointer', { hasText: vin }).click();
    await sheet.getByRole('button', { name: 'Approve', exact: true }).first().click();
    await page.getByRole('button', { name: 'Confirm approval' }).click();
    await expect(version).toHaveText('v2');

    await page.getByRole('button', { name: 'Close drawer' }).click();
    await page.getByRole('tab', { name: /Approved/ }).click();
    await expect(page).toHaveURL(/tab=approved/);
    const approvedCard = page.locator('div.cursor-pointer', { hasText: vin });
    await expect(approvedCard).toBeVisible();

    // Step 3: mark it done. It leaves the Approved stage but stays in the vehicle's history.
    await approvedCard.click();
    await sheet.getByRole('button', { name: 'Mark done', exact: true }).first().click();
    await page.getByRole('button', { name: 'Confirm completion' }).click();
    await expect(sheet.getByText('Open action', { exact: true })).toBeHidden();
    await expect(sheet.getByText('Done', { exact: true }).first()).toBeVisible();

    await page.getByRole('button', { name: 'Close drawer' }).click();
    await expect(page.locator('div.cursor-pointer', { hasText: vin })).toHaveCount(0);
});
