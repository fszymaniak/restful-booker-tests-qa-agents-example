import type { Locator, Page } from '@playwright/test';
import { isoDate } from '../test-data.ts';

/** /reservation/{roomId}: calendar, price summary and guest form of one room. */
export class ReservationPage {
  readonly priceSummary: Locator;

  constructor(private readonly page: Page) {
    this.priceSummary = page.locator('.card', { has: page.getByRole('heading', { name: 'Price Summary' }) }).last();
  }

  async open(roomId: number, checkin: Date, checkout: Date): Promise<this> {
    await this.page.goto(`/reservation/${roomId}?checkin=${isoDate(checkin)}&checkout=${isoDate(checkout)}`);
    return this;
  }
}
