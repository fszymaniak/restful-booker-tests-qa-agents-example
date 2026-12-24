import { test, type Locator, type Page } from '@playwright/test';
import { settings } from '../settings.ts';
import { uniqueTag } from '../test-data.ts';

/** /admin: the login form of the B&B's admin panel. */
export class AdminLoginPage {
  readonly alert: Locator;

  constructor(private readonly page: Page) {
    this.alert = page.locator('.alert');
  }

  async open(): Promise<this> {
    await this.page.goto('/admin');
    return this;
  }

  async login(username: string, password: string): Promise<void> {
    await this.page.locator('#username').fill(username);
    await this.page.locator('#password').fill(password);
    await this.page.locator('#doLogin').click();
  }

  async loginAsAdmin(): Promise<AdminRoomsPage> {
    await this.open();
    await this.login(settings.ui.username, settings.ui.password);
    await this.page.waitForURL('**/admin/rooms');
    return new AdminRoomsPage(this.page);
  }
}

export interface Room {
  name: string;
  type: 'Single' | 'Twin' | 'Double' | 'Family' | 'Suite';
  accessible: boolean;
  price: number;
  features: string[];
}

/**
 * A room with a unique name (the admin form is shared by everyone using the demo),
 * and a three-digit price that cannot appear inside that name.
 */
export function randomRoom(): Room {
  return {
    name: uniqueTag(),
    type: 'Family',
    accessible: false,
    price: 100 + Math.floor(Math.random() * 900),
    features: ['WiFi', 'Views'],
  };
}

/** /admin/rooms: the room list and the form that adds a room. */
export class AdminRoomsPage {
  readonly rooms: Locator;

  constructor(private readonly page: Page) {
    this.rooms = page.getByTestId('roomlisting');
  }

  room(name: string): Locator {
    return this.rooms.filter({ has: this.page.locator(`[id='roomName${name}']`) });
  }

  /** The cells of a room row carry ids such as "roomPrice150" or "typeFamily", so they are found by prefix. */
  cell(name: string, column: 'type' | 'accessible' | 'roomPrice' | 'details'): Locator {
    return this.room(name).locator(`[id^='${column}']`);
  }

  async createRoom(room: Room): Promise<void> {
    await this.page.getByTestId('roomName').fill(room.name);
    await this.page.locator('#type').selectOption(room.type);
    await this.page.locator('#accessible').selectOption(String(room.accessible));
    await this.page.locator('#roomPrice').fill(String(room.price));
    for (const feature of room.features) {
      await this.page.locator(`input[name=featureCheck][value='${feature}']`).check();
    }
    await this.page.locator('#createRoom').click();
  }

  async deleteRoom(name: string): Promise<void> {
    await clickIcon(this.room(name).locator('.roomDelete'));
  }

  /** Best-effort removal for clean-up: never throws, so it cannot hide the test's own failure. */
  async tryDeleteRoom(name: string): Promise<void> {
    try {
      if ((await this.room(name).count()) > 0) {
        await this.deleteRoom(name);
      }
    } catch (error) {
      console.warn(`Clean-up could not delete room ${name}: ${String(error)}`);
    }
  }
}

/** /admin/message: the inbox of contact messages. */
export class AdminMessagesPage {
  constructor(private readonly page: Page) {}

  async open(): Promise<this> {
    await this.page.goto('/admin/message');
    return this;
  }

  messageFrom(name: string): Locator {
    return this.page.locator('.detail', { has: this.page.getByText(name, { exact: true }) });
  }

  async deleteMessageFrom(name: string): Promise<void> {
    await clickIcon(this.messageFrom(name).locator("[data-testid^='DeleteMessage']"));
  }
}

/**
 * The admin delete controls are icon-font glyphs (Font Awesome from a CDN).
 * A real click is used whenever the glyph has a size; only when the font did not load
 * (zero-size element, e.g. a network that blocks the CDN) the click event is dispatched.
 */
async function clickIcon(icon: Locator): Promise<void> {
  const box = await icon.boundingBox();
  if (box !== null && box.width > 0 && box.height > 0) {
    await icon.click();
    return;
  }
  test.info().annotations.push({ type: 'note', description: 'Icon has no size (icon font not loaded); dispatched the click event.' });
  await icon.dispatchEvent('click');
}
