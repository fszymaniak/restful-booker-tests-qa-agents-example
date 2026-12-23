import { test as base } from '@playwright/test';
import { RestfulBookerApi, type Credentials } from './client.ts';
import type { Booking, CreatedBooking } from './schemas.ts';
import { settings } from '../settings.ts';

interface ApiFixtures {
  api: RestfulBookerApi;
  admin: Credentials;
  /** Admin token for this test. */
  token: string;
  /** Creates bookings through the API and deletes them after the test. */
  createBooking: (booking: Booking) => Promise<CreatedBooking>;
}

export const test = base.extend<ApiFixtures>({
  api: async ({ request }, use) => {
    await use(new RestfulBookerApi(request));
  },

  admin: async ({}, use) => {
    await use({ ...settings.api });
  },

  token: async ({ api, admin }, use) => {
    await use(await api.token(admin));
  },

  createBooking: async ({ api, admin }, use) => {
    const created: number[] = [];
    await use(async booking => {
      const result = await api.createBookingOrFail(booking);
      created.push(result.bookingid);
      return result;
    });
    // Leave the shared instance as we found it. Clean-up never fails or masks the test:
    // a booking the test already deleted simply answers 405 (known bug #10).
    for (const id of created) {
      await api.deleteBooking(id, { basic: admin }).catch(() => undefined);
    }
  },
});

export { expect } from '@playwright/test';
