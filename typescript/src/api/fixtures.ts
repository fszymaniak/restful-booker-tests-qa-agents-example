import { test as base } from '@playwright/test';
import { RestfulBookerApi, type Auth, type Credentials } from './client.ts';
import type { Booking, CreatedBooking } from './schemas.ts';
import { settings } from '../settings.ts';

/** The two ways the API accepts for writes; tests of a write run once for each. */
export const authMethods = ['token cookie', 'basic auth'] as const;
export type AuthMethod = (typeof authMethods)[number];

interface ApiFixtures {
  api: RestfulBookerApi;
  admin: Credentials;
  /** Admin token for this test. */
  token: string;
  /** Valid admin auth of the given kind (a fresh token for 'token cookie'). */
  adminAuth: (method: AuthMethod) => Promise<Auth>;
  /** Deletes the booking after the test; for bookings a test creates without createBooking. */
  trackBooking: (id: number) => void;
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

  adminAuth: async ({ api, admin }, use) => {
    await use(async method => (method === 'token cookie' ? { token: await api.token(admin) } : { basic: admin }));
  },

  trackBooking: async ({ api, admin }, use) => {
    const created = new Set<number>();
    await use(id => created.add(id));
    // Leave the shared instance as we found it. Clean-up never fails or masks the test:
    // a booking the test already deleted simply answers 405 (known bug #10).
    for (const id of created) {
      await api.deleteBooking(id, { basic: admin }).catch(() => undefined);
    }
  },

  createBooking: async ({ api, trackBooking }, use) => {
    await use(async booking => {
      const result = await api.createBookingOrFail(booking);
      trackBooking(result.bookingid);
      return result;
    });
  },
});

export { expect } from '@playwright/test';
