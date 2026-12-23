import { expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { Booking, BookingIds } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';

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
});

test.describe('GET /booking', () => {
  test('filtering by name finds only the matching booking', async ({ api, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    const response = await api.getBookingIds({ firstname: booking.firstname, lastname: booking.lastname });

    expect(response.status()).toBe(200);
    expect(await read(BookingIds, response)).toEqual([{ bookingid }]);
  });
});

test.describe('DELETE /booking/:id', () => {
  test('with a token, deletes the booking', async ({ api, token, createBooking }) => {
    const { bookingid } = await createBooking(validBooking());

    const response = await api.deleteBooking(bookingid, { token });

    expect(response.status()).toBe(201);
    expect((await api.getBooking(bookingid)).status()).toBe(404);
  });

  test('with basic auth, deletes the booking', async ({ api, admin, createBooking }) => {
    const { bookingid } = await createBooking(validBooking());

    const response = await api.deleteBooking(bookingid, { basic: admin });

    expect(response.status()).toBe(201);
    expect((await api.getBooking(bookingid)).status()).toBe(404);
  });

  const refused = [
    { name: 'no authentication', auth: undefined },
    { name: 'an invalid token', auth: { token: 'not-a-real-token' } },
    { name: 'wrong basic credentials', auth: { basic: { username: 'admin', password: 'wrong-password' } } },
  ];
  for (const { name, auth } of refused) {
    test(`with ${name}, returns 403 and keeps the booking`, async ({ api, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const response = await api.deleteBooking(bookingid, auth);

      expect(response.status()).toBe(403);
      expect(await response.text()).toBe('Forbidden');
      expect(await read(Booking, await api.getBooking(bookingid))).toEqual(booking);
    });
  }
});
