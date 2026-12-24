import type { Locator, Page } from '@playwright/test';
import { email, firstName, isoDate, phone, uniqueTag } from '../test-data.ts';

export interface Guest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
}

/** A valid guest; the last name is a unique tag. */
export function randomGuest(): Guest {
  return { firstName: firstName(), lastName: uniqueTag(), email: email(), phone: phone() };
}

const monthFormat = new Intl.DateTimeFormat('en-GB', { month: 'long', year: 'numeric', timeZone: 'UTC' });

const months = Array.from({ length: 12 }, (_, m) =>
  new Intl.DateTimeFormat('en-GB', { month: 'long', timeZone: 'UTC' }).format(Date.UTC(2000, m, 1)),
);

/** "June 2029": the calendar's month label for a date. */
export function monthLabel(date: Date): string {
  return monthFormat.format(date);
}

/** /reservation/{roomId}: calendar, price summary and guest form of one room. */
export class ReservationPage {
  readonly priceSummary: Locator;
  readonly reserveNowButton: Locator;
  readonly validationAlert: Locator;
  readonly confirmation: Locator;
  readonly calendarMonth: Locator;

  constructor(private readonly page: Page) {
    this.priceSummary = page.locator('.card', { has: page.getByRole('heading', { name: 'Price Summary' }) }).last();
    this.reserveNowButton = page.getByRole('button', { name: 'Reserve Now' });
    this.validationAlert = page.locator('.alert-danger');
    this.confirmation = page.locator('.booking-card', { hasText: 'Booking Confirmed' });
    this.calendarMonth = page.locator('.rbc-toolbar-label');
  }

  async open(roomId: number, checkin: Date, checkout: Date): Promise<this> {
    await this.page.goto(`/reservation/${roomId}?checkin=${isoDate(checkin)}&checkout=${isoDate(checkout)}`);
    return this;
  }

  /** The first click on "Reserve Now" only reveals the guest form. */
  async openGuestForm(): Promise<void> {
    await this.reserveNowButton.click();
    await this.page.locator('input[name=firstname]').waitFor();
  }

  async submitGuest(guest: Guest): Promise<void> {
    await this.page.locator('input[name=firstname]').fill(guest.firstName);
    await this.page.locator('input[name=lastname]').fill(guest.lastName);
    await this.page.locator('input[name=email]').fill(guest.email);
    await this.page.locator('input[name=phone]').fill(guest.phone);
    await this.reserveNowButton.click();
  }

  /** Pages the availability calendar forward to the month of `date`. */
  async showMonth(date: Date): Promise<void> {
    const label = this.calendarMonth;
    await label.waitFor();
    const shown = await label.innerText();
    const [monthName = '', year = ''] = shown.trim().split(/\s+/);
    const month = months.indexOf(monthName);
    if (month < 0 || !/^\d{4}$/.test(year)) {
      throw new Error(`Unexpected calendar month label: "${shown}".`);
    }
    const clicks = (date.getUTCFullYear() - Number(year)) * 12 + date.getUTCMonth() - month;
    for (let i = 0; i < clicks; i++) {
      await this.page.getByRole('button', { name: 'Next', exact: true }).click();
    }
    await label.filter({ hasText: monthLabel(date) }).waitFor();
  }

  /** "Unavailable" events in the calendar week that contains `date` (of the month shown). */
  unavailableInWeekOf(date: Date): Locator {
    const day = String(date.getUTCDate()).padStart(2, '0');
    const cell = this.page.locator('.rbc-date-cell:not(.rbc-off-range)', { hasText: new RegExp(`^${day}$`) });
    return this.page.locator('.rbc-month-row', { has: cell }).locator('.rbc-event', { hasText: 'Unavailable' });
  }
}
