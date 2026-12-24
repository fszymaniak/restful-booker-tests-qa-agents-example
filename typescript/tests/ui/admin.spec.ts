import { expect, test } from '@playwright/test';
import { AdminLoginPage, randomRoom } from '../../src/ui/admin-pages.ts';

test.describe('admin login', () => {
  test('with valid credentials, opens room management', { tag: '@smoke' }, async ({ page }) => {
    const rooms = await new AdminLoginPage(page).loginAsAdmin();

    await expect(page.getByRole('link', { name: 'Rooms' })).toBeVisible();
    await expect(rooms.rooms.first()).toBeVisible();
  });

  for (const [username, password] of [
    ['admin', 'wrong-password'],
    ['nobody', 'password'],
  ] as const) {
    test(`as ${username} / ${password}, shows "Invalid credentials"`, async ({ page }) => {
      const login = await new AdminLoginPage(page).open();

      await login.login(username, password);

      await expect(login.alert).toHaveText('Invalid credentials');
      await expect(page).not.toHaveURL(/\/admin\/rooms/);
    });
  }
});

test.describe('admin rooms', () => {
  test('creating and deleting a room updates the room list', { tag: '@e2e' }, async ({ page }) => {
    const rooms = await new AdminLoginPage(page).loginAsAdmin();
    const room = randomRoom();

    try {
      await rooms.createRoom(room);

      await expect(rooms.room(room.name)).toHaveCount(1);
      await expect(rooms.cell(room.name, 'type')).toHaveText(room.type);
      await expect(rooms.cell(room.name, 'accessible')).toHaveText(String(room.accessible));
      await expect(rooms.cell(room.name, 'roomPrice')).toHaveText(String(room.price));
      await expect(rooms.cell(room.name, 'details')).toHaveText(room.features.join(', '));

      await rooms.deleteRoom(room.name);

      await expect(rooms.room(room.name)).toHaveCount(0);
    } finally {
      await rooms.tryDeleteRoom(room.name);
    }
  });
});
