import { authMethods, expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { Booking } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

test.describe('POST /booking', () => {
  test('creates the booking and returns it with a new id', { tag: '@smoke' }, async ({ createBooking }) => {
    const booking = validBooking();

    const created = await createBooking(booking);

    expect(created.bookingid).toBeGreaterThan(0);
    expect(created.booking).toEqual(booking);
  });

  test('without additionalneeds, the booking is stored without it', async ({ api, createBooking }) => {
    const { additionalneeds: _, ...booking } = validBooking();

    const { bookingid } = await createBooking(booking);

    expect(await read(Booking, await api.getBooking(bookingid))).toEqual(booking);
  });
});

test.describe('GET /booking/:id', () => {
  test('returns the booking exactly as it was created', { tag: '@smoke' }, async ({ api, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    const response = await api.getBooking(bookingid);

    expect(response.status()).toBe(200);
    expect(await read(Booking, response)).toEqual(booking);
  });

  test('an id that does not exist returns 404', async ({ api }) => {
    const response = await api.getBooking(2_147_483_647);

    expect(response.status()).toBe(404);
    expect(await response.text()).toBe('Not Found');
  });

  for (const id of ['abc', '-1']) {
    test(`an invalid id (${id}) returns 404`, async ({ api }) => {
      const response = await api.getBooking(id);

      expect(response.status()).toBe(404);
      expect(await response.text()).toBe('Not Found');
    });
  }
});

test.describe('DELETE /booking/:id', () => {
  for (const method of authMethods) {
    test(`with ${method}, deletes the booking`, async ({ api, adminAuth, createBooking }) => {
      const { bookingid } = await createBooking(validBooking());

      const response = await api.deleteBooking(bookingid, await adminAuth(method));

      // Documented: DELETE answers 201 Created.
      expect(response.status()).toBe(201);
      expect((await api.getBooking(bookingid)).status()).toBe(404);
    });
  }

  test('twice, the second answers 405 instead of 404', knownBug(Issue.MissingBookingReturns405), async ({ api, admin, createBooking }) => {
    const { bookingid } = await createBooking(validBooking());
    expect((await api.deleteBooking(bookingid, { basic: admin })).status()).toBe(201);

    const second = await api.deleteBooking(bookingid, { basic: admin });

    // Expected: 404 Not Found, like GET of the same id. Actual: 405 Method Not Allowed.
    expect(second.status()).toBe(405);
  });
});
