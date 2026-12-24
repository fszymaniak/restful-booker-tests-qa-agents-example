import { authMethods, expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { Booking } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

test.describe('PATCH /booking/:id', () => {
  for (const method of authMethods) {
    test(`with ${method}, changes only the given fields`, { tag: '@smoke' }, async ({ api, adminAuth, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const response = await api.partialUpdateBooking(bookingid, { firstname: 'Patched', totalprice: 42 }, await adminAuth(method));

      const expected = { ...booking, firstname: 'Patched', totalprice: 42 };
      expect(response.status()).toBe(200);
      expect(await read(Booking, response)).toEqual(expected);
      expect(await api.bookingOrFail(bookingid)).toEqual(expected);
    });
  }

  test('of the nested dates, replaces both dates', async ({ api, admin, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);
    const bookingdates = { checkin: '2040-01-01', checkout: '2040-01-05' };

    const response = await api.partialUpdateBooking(bookingid, { bookingdates }, { basic: admin });

    const expected = { ...booking, bookingdates };
    expect(response.status()).toBe(200);
    expect(await read(Booking, response)).toEqual(expected);
    expect(await api.bookingOrFail(bookingid)).toEqual(expected);
  });

  test('of every other field, changes them and keeps the rest', async ({ api, admin, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);
    const patch = { lastname: booking.lastname + 'x', depositpaid: !booking.depositpaid, additionalneeds: 'Late checkout' };

    const response = await api.partialUpdateBooking(bookingid, patch, { basic: admin });

    expect(response.status()).toBe(200);
    expect(await api.bookingOrFail(bookingid)).toEqual({ ...booking, ...patch });
  });

  test('with an empty body, keeps the booking', async ({ api, admin, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    const response = await api.partialUpdateBooking(bookingid, {}, { basic: admin });

    expect(response.status()).toBe(200);
    expect(await api.bookingOrFail(bookingid)).toEqual(booking);
  });

  test('of a booking that does not exist, returns 405 instead of 404', knownBug(Issue.MissingBookingReturns405), async ({ api, admin }) => {
    const response = await api.partialUpdateBooking(2_147_483_647, { firstname: 'Ghost' }, { basic: admin });

    // Expected: 404 Not Found, like GET of the same id. Actual: 405 Method Not Allowed.
    expect(response.status()).toBe(405);
  });
});
