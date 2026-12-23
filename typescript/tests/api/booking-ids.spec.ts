import { expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { BookingIds } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';
import { shiftIsoDate, uniqueTag } from '../../src/test-data.ts';

/**
 * Date filters are always combined with the booking's unique last name,
 * so other users' data on a shared instance cannot change the result.
 */
test.describe('GET /booking', () => {
  test('without a filter, lists a new booking', { tag: '@smoke' }, async ({ api, createBooking }) => {
    const { bookingid } = await createBooking(validBooking());

    const response = await api.getBookingIds();

    expect(response.status()).toBe(200);
    expect(await read(BookingIds, response)).toContainEqual({ bookingid });
  });

  test('by first and last name, returns only that booking', async ({ api, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    expect(await api.bookingIdsOrFail({ firstname: booking.firstname, lastname: booking.lastname })).toEqual([bookingid]);
  });

  test('by first name only, returns that booking', async ({ api, createBooking }) => {
    const booking = validBooking({ firstname: uniqueTag() });
    const { bookingid } = await createBooking(booking);

    expect(await api.bookingIdsOrFail({ firstname: booking.firstname })).toEqual([bookingid]);
  });

  test('by a last name several bookings share, returns all of them', async ({ api, createBooking }) => {
    const lastname = uniqueTag();
    const created: number[] = [];
    for (const firstname of ['Ann', 'Bob', 'Cid']) {
      created.push((await createBooking(validBooking({ firstname, lastname }))).bookingid);
    }

    const ids = await api.bookingIdsOrFail({ lastname });

    expect(ids.toSorted((a, b) => a - b)).toEqual(created.toSorted((a, b) => a - b));
  });

  test('by an unknown name, returns an empty list', async ({ api }) => {
    expect(await api.bookingIdsOrFail({ lastname: 'NoSuchGuest' + uniqueTag() })).toEqual([]);
  });

  test('after a delete, no longer lists the booking', async ({ api, admin, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);
    expect((await api.deleteBooking(bookingid, { basic: admin })).status()).toBe(201);

    expect(await api.bookingIdsOrFail({ lastname: booking.lastname })).toEqual([]);
  });

  test.describe('checkin filter', () => {
    test('a day before the checkin includes the booking', async ({ api, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const ids = await api.bookingIdsOrFail({ lastname: booking.lastname, checkin: shiftIsoDate(booking.bookingdates.checkin, -1) });

      expect(ids).toEqual([bookingid]);
    });

    test('a day after the checkin excludes the booking', async ({ api, createBooking }) => {
      const booking = validBooking();
      await createBooking(booking);

      const ids = await api.bookingIdsOrFail({ lastname: booking.lastname, checkin: shiftIsoDate(booking.bookingdates.checkin, 1) });

      expect(ids).toEqual([]);
    });

    test('on the checkin day excludes the booking instead of including it', knownBug(Issue.CheckinFilterExcludesSameDay), async ({ api, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const dayBefore = await api.bookingIdsOrFail({ lastname: booking.lastname, checkin: shiftIsoDate(booking.bookingdates.checkin, -1) });
      const sameDay = await api.bookingIdsOrFail({ lastname: booking.lastname, checkin: booking.bookingdates.checkin });

      // Control: the filter does find the booking.
      expect(dayBefore).toEqual([bookingid]);
      // Documented: checkin >= the date, so the booking should be listed. Actual: it is left out.
      expect(sameDay).toEqual([]);
    });
  });

  test.describe('checkout filter', () => {
    test('on the checkout day includes the booking', async ({ api, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const ids = await api.bookingIdsOrFail({ lastname: booking.lastname, checkout: booking.bookingdates.checkout });

      expect(ids).toEqual([bookingid]);
    });

    test('applies <= instead of the documented >=', knownBug(Issue.CheckoutFilterIsInverted), async ({ api, createBooking }) => {
      const booking = validBooking();
      const { bookingid } = await createBooking(booking);

      const dayBefore = await api.bookingIdsOrFail({ lastname: booking.lastname, checkout: shiftIsoDate(booking.bookingdates.checkout, -1) });
      const dayAfter = await api.bookingIdsOrFail({ lastname: booking.lastname, checkout: shiftIsoDate(booking.bookingdates.checkout, 1) });

      // Documented >= would include the booking for the day before and exclude it for the day after.
      expect(dayBefore).toEqual([]);
      expect(dayAfter).toEqual([bookingid]);
    });
  });

  test('checkin and checkout together include a booking inside the range', async ({ api, createBooking }) => {
    const booking = validBooking();
    const { bookingid } = await createBooking(booking);

    // Checkout is the date itself: the one value both the documented (>=) and the actual (<=) rule include.
    const ids = await api.bookingIdsOrFail({
      lastname: booking.lastname,
      checkin: shiftIsoDate(booking.bookingdates.checkin, -1),
      checkout: booking.bookingdates.checkout,
    });

    expect(ids).toEqual([bookingid]);
  });

  test('an invalid date filter returns 500 instead of 400', knownBug(Issue.InvalidDateFilterReturns500), async ({ api }) => {
    const response = await api.getBookingIds({ checkin: 'not-a-date' });

    // Expected: 400 Bad Request. Actual: 500 with a plain-text body.
    expect(response.status()).toBe(500);
    expect(await response.text()).toBe('Internal Server Error');
  });
});
