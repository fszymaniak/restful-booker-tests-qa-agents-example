import { expect, test } from '@playwright/test';
import { AdminLoginPage, AdminMessagesPage } from '../../src/ui/admin-pages.ts';
import { HomePage, randomContactMessage } from '../../src/ui/home-page.ts';

test.describe('contact form', () => {
  test('with valid data, thanks the sender by name', { tag: '@smoke' }, async ({ page }) => {
    const home = await new HomePage(page).open();
    const message = randomContactMessage();

    await home.sendMessage(message);

    await expect(home.contactSection).toContainText(`Thanks for getting in touch ${message.name}!`);
    await expect(home.contactSection).toContainText(message.subject);
  });

  test('empty, shows every validation error', async ({ page }) => {
    const home = await new HomePage(page).open();

    await home.submitContactForm();

    for (const error of [
      'Name may not be blank',
      'Email may not be blank',
      'Phone may not be blank',
      'Subject may not be blank',
      'Message may not be blank',
      'Phone must be between 11 and 21 characters.',
      'Subject must be between 5 and 100 characters.',
      'Message must be between 20 and 2000 characters.',
    ]) {
      await expect.soft(home.contactAlerts).toContainText(error);
    }
  });

  test('with a too short message, shows the length error', async ({ page }) => {
    const home = await new HomePage(page).open();

    await home.sendMessage(randomContactMessage({ body: 'Too short' }));

    await expect(home.contactAlerts).toContainText('Message must be between 20 and 2000 characters.');
    await expect(home.contactSection).not.toContainText('Thanks for getting in touch');
  });

  test('a sent message appears in the admin inbox', { tag: '@e2e' }, async ({ page }) => {
    const home = await new HomePage(page).open();
    const message = randomContactMessage();
    await home.sendMessage(message);
    await expect(home.contactSection).toContainText('Thanks for getting in touch');

    await new AdminLoginPage(page).loginAsAdmin();
    const inbox = await new AdminMessagesPage(page).open();

    await expect(inbox.messageFrom(message.name)).toContainText(message.subject);

    // Leave the shared inbox as we found it.
    await inbox.deleteMessageFrom(message.name);
    await expect(inbox.messageFrom(message.name)).toHaveCount(0);
  });
});
