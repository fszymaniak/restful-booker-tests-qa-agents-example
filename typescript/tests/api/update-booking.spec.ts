import { authMethods, expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { Booking } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

test.describe('PUT /booking/:id', () => {
  for (const method of authMethods) {
    test(`with ${method}, replaces the whole booking`, { tag: '@smoke' }, async ({ api, adminAuth, createBooking }) => {
      const { bookingid } = await createBooking(validBooking());
      const replacement = validBooking();

      const response = await api.updateBooking(bookingid, replacement, await adminAuth(method));

      expect(response.status()).toBe(200);
      expect(await read(Booking, response)).toEqual(replacement);
      expect(await api.bookingOrFail(bookingid)).toEqual(replacement);
    });
  }

  test('with an incomplete body, returns 400 and keeps the booking', async ({ api, admin, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    const response = await api.updateBookingRaw(bookingid, { firstname: 'OnlyName' }, { basic: admin });

    expect(response.status()).toBe(400);
    expect(await api.bookingOrFail(bookingid)).toEqual(booking);
  });

  test('of a booking that does not exist, returns 405 instead of 404', knownBug(Issue.MissingBookingReturns405), async ({ api, admin }) => {
    const response = await api.updateBooking(2_147_483_647, validBooking(), { basic: admin });

    // Expected: 404 Not Found, like GET of the same id. Actual: 405 Method Not Allowed.
    expect(response.status()).toBe(405);
  });
});
