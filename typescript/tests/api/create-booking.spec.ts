import { z } from 'zod';
import { expect, test } from '../../src/api/fixtures.ts';
import { MediaType, read } from '../../src/api/client.ts';
import { Booking, BookingDates, CreatedBooking } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

/** URL-encoded booking, with the nested dates as bookingdates[checkin] and bookingdates[checkout]. */
function toForm(booking: Booking): string {
  const form = new URLSearchParams({
    firstname: booking.firstname,
    lastname: booking.lastname,
    totalprice: String(booking.totalprice),
    depositpaid: String(booking.depositpaid),
    'bookingdates[checkin]': booking.bookingdates.checkin,
    'bookingdates[checkout]': booking.bookingdates.checkout,
  });
  if (booking.additionalneeds !== undefined) {
    form.set('additionalneeds', booking.additionalneeds);
  }
  return form.toString();
}

/** The created booking with one field loosened, for pins of values the strict contract rejects. */
function createdWith<T extends z.ZodRawShape>(booking: T) {
  return CreatedBooking.extend({ booking: Booking.extend(booking) });
}

test.describe('POST /booking, other request formats', () => {
  test('a form-urlencoded body with Accept: JSON stores the booking', async ({ api, trackBooking }) => {
    // depositpaid=true on purpose: false is broken in forms (known bug #36, pinned below).
    const booking = validBooking();

    const response = await api.createBookingRaw(toForm(booking), MediaType.form);

    expect(response.status()).toBe(200);
    const { bookingid } = await read(CreatedBooking, response);
    trackBooking(bookingid);
    expect(await api.bookingOrFail(bookingid)).toEqual(booking);
  });

  test(
    'a form-urlencoded body with depositpaid=false is stored as true',
    knownBug(Issue.FormDepositPaidFalseStoredAsTrue),
    async ({ api, trackBooking }) => {
      const booking = validBooking({ depositpaid: false });

      const response = await api.createBookingRaw(toForm(booking), MediaType.form);

      expect(response.status()).toBe(200);
      const { bookingid } = await read(CreatedBooking, response);
      trackBooking(bookingid);
      // Expected: stored as false, like the same booking sent as JSON. Actual: like XML (#16), every value becomes true.
      expect(await api.bookingOrFail(bookingid)).toEqual({ ...booking, depositpaid: true });
    },
  );

  test('malformed JSON returns 400', async ({ api }) => {
    const response = await api.createBookingRaw('{not json', MediaType.json);

    expect(response.status()).toBe(400);
    expect(await response.text()).toBe('Bad Request');
  });

  test(
    'Accept: form-urlencoded answers an error text, yet stores the booking',
    knownBug(Issue.FormUrlEncodedResponseIsBroken),
    async ({ api, trackBooking }) => {
      const booking = validBooking();

      const response = await api.createBookingRaw(toForm(booking), MediaType.form, MediaType.form);

      // Expected: the created booking, URL-encoded as documented. Actual: a JavaScript error message.
      expect(response.status()).toBe(200);
      expect(await response.text()).toBe('formurlencoded is not a function');
      const ids = await api.bookingIdsOrFail({ lastname: booking.lastname });
      ids.forEach(trackBooking);
      expect(ids, 'the booking is stored even though the response is an error').toHaveLength(1);
    },
  );

  test(
    'an unsupported Accept answers 418, yet stores the booking',
    knownBug(Issue.UnsupportedAcceptReturns418ButStores),
    async ({ api, trackBooking }) => {
      const booking = validBooking();

      const response = await api.createBookingRaw(JSON.stringify(booking), MediaType.json, 'text/plain');

      // Expected: 406 with nothing stored, or the booking in a supported format. Actual: 418 and a stored booking.
      expect(response.status()).toBe(418);
      expect(await response.text()).toBe("I'm a Teapot");
      const ids = await api.bookingIdsOrFail({ lastname: booking.lastname });
      ids.forEach(trackBooking);
      expect(ids, 'the booking is stored even though the response is an error').toHaveLength(1);
    },
  );
});

test.describe('POST /booking, invalid bookings', () => {
  const { bookingdates: _, ...withoutDates } = validBooking();
  const missingFields = [
    { name: 'only a first name', body: { firstname: 'Jim' } },
    { name: 'an empty object', body: {} },
    { name: 'no booking dates', body: withoutDates },
  ];
  for (const { name, body } of missingFields) {
    test(`with ${name}, returns 500 instead of 400`, knownBug(Issue.MissingFieldsReturn500), async ({ api }) => {
      const response = await api.createBookingRaw(JSON.stringify(body), MediaType.json);

      // Expected: 400 Bad Request naming the missing fields.
      expect(response.status()).toBe(500);
      expect(await response.text()).toBe('Internal Server Error');
    });
  }

  test('a decimal price is truncated instead of stored', knownBug(Issue.DecimalPriceIsTruncated), async ({ api, createBooking }) => {
    const { bookingid, booking } = await createBooking(validBooking({ totalprice: 10.75 }));

    // totalprice is documented as a Number; 10.75 comes back as 10.
    expect(booking.totalprice).toBe(10);
    expect((await api.bookingOrFail(bookingid)).totalprice).toBe(10);
  });

  test('a non-numeric price is stored as null instead of rejected', knownBug(Issue.NonNumericPriceStoredAsNull), async ({ api, trackBooking }) => {
    const body = { ...validBooking(), totalprice: 'abc' };

    const response = await api.createBookingRaw(JSON.stringify(body), MediaType.json);

    // Expected: 400 Bad Request. Actual: 200, and the price is gone.
    expect(response.status()).toBe(200);
    const created = await read(createdWith({ totalprice: z.null() }), response);
    trackBooking(created.bookingid);
    expect(created.booking.totalprice).toBeNull();
  });

  test('an invalid date is stored as "0NaN-aN-aN" instead of rejected', knownBug(Issue.InvalidDateStoredAsNaN), async ({ api, trackBooking }) => {
    const booking = validBooking();
    const body = { ...booking, bookingdates: { ...booking.bookingdates, checkin: 'not-a-date' } };

    const response = await api.createBookingRaw(JSON.stringify(body), MediaType.json);

    // Expected: 400 Bad Request. Actual: 200, with a date that is no date.
    expect(response.status()).toBe(200);
    const dates = BookingDates.extend({ checkin: z.literal('0NaN-aN-aN') });
    const created = await read(createdWith({ bookingdates: dates }), response);
    trackBooking(created.bookingid);
    expect(created.booking.bookingdates.checkout).toBe(booking.bookingdates.checkout);
  });

  test(
    'a checkout before the checkin is stored as sent instead of rejected',
    knownBug(Issue.CheckoutBeforeCheckinAccepted),
    async ({ api, createBooking }) => {
      const booking = validBooking();
      const { checkin, checkout } = booking.bookingdates;
      const reversed = { ...booking, bookingdates: { checkin: checkout, checkout: checkin } };

      const { bookingid } = await createBooking(reversed);

      // Expected: 400 Bad Request. Actual: stored, with a stay that ends before it starts.
      expect(await api.bookingOrFail(bookingid)).toEqual(reversed);
    },
  );
});
