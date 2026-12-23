import { expect, test } from '@playwright/test';
import { HomePage } from '../../src/ui/home-page.ts';

test('the home page shows the B&B with bookable rooms', { tag: '@smoke' }, async ({ page }) => {
  const home = await new HomePage(page).open();

  await expect(page).toHaveTitle('Restful-booker-platform demo');
  await expect(page.getByRole('heading', { name: 'Welcome to Shady Meadows B&B' })).toBeVisible();
  await expect(home.roomCards.first()).toBeVisible();
  await expect(home.bookNowLink(home.roomCards.first())).toBeVisible();
});

test('the Admin link opens the login page', async ({ page }) => {
  await new HomePage(page).open();

  await page.getByRole('navigation').getByRole('link', { name: 'Admin' }).click();

  await expect(page).toHaveURL(/\/admin$/);
  await expect(page.locator('#doLogin')).toBeVisible();
});
