import { expect, test } from '../../src/api/fixtures.ts';
import { MediaType, read } from '../../src/api/client.ts';
import { CreatedBooking } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { bookingFromXml, bookingToXml, child, parseXml } from '../../src/api/xml.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

test.describe('POST /booking as XML', () => {
  test('stores every field and answers with the created booking', async ({ api, trackBooking }) => {
    // depositpaid=true on purpose: false is broken in XML (known bug #16, pinned below).
    const booking = validBooking({ depositpaid: true });

    const response = await api.createBookingRaw(bookingToXml(booking), MediaType.textXml, MediaType.xml);

    expect(response.status(), await response.text()).toBe(200);
    const root = parseXml(await response.text());
    expect(root.name).toBe('created-booking');
    const bookingid = Number(child(root, 'bookingid').text);
    trackBooking(bookingid);
    expect(bookingFromXml(child(root, 'booking'))).toEqual(booking);
    expect(await api.bookingOrFail(bookingid)).toEqual(booking);
  });

  test('depositpaid=false is stored as true', knownBug(Issue.XmlDepositPaidFalseStoredAsTrue), async ({ api, trackBooking }) => {
    const booking = validBooking({ depositpaid: false });

    const response = await api.createBookingRaw(bookingToXml(booking), MediaType.textXml);

    expect(response.status(), await response.text()).toBe(200);
    const { bookingid } = await read(CreatedBooking, response);
    trackBooking(bookingid);
    // Expected: stored as false, like the same booking sent as JSON. Actual: every XML value becomes true.
    expect(await api.bookingOrFail(bookingid)).toEqual({ ...booking, depositpaid: true });
  });

  test(
    'with "text/xml; charset=utf-8" returns 500 instead of creating',
    knownBug(Issue.XmlWithCharsetReturns500),
    async ({ api }) => {
      const booking = validBooking();

      const response = await api.createBookingRaw(bookingToXml(booking), `${MediaType.textXml}; charset=utf-8`, MediaType.xml);

      // Expected: the same as plain text/xml (see the first test). Actual: 500 and nothing stored.
      expect(response.status()).toBe(500);
      expect(await response.text()).toBe('Internal Server Error');
      expect(await api.bookingIdsOrFail({ lastname: booking.lastname })).toEqual([]);
    },
  );
});

test.describe('GET /booking/:id as XML', () => {
  test('returns every field', async ({ api, createBooking }) => {
    const { bookingid, booking } = await createBooking(validBooking());

    const response = await api.getBooking(bookingid, MediaType.xml);

    expect(response.status()).toBe(200);
    const root = parseXml(await response.text());
    expect(root.name).toBe('booking');
    expect(bookingFromXml(root)).toEqual(booking);
  });
});

test.describe('XML responses', () => {
  test('of GET and POST are labelled text/html instead of XML', knownBug(Issue.XmlServedAsTextHtml), async ({ api, createBooking, trackBooking }) => {
    const { bookingid } = await createBooking(validBooking());

    const get = await api.getBooking(bookingid, MediaType.xml);
    const post = await api.createBookingRaw(bookingToXml(validBooking()), MediaType.textXml, MediaType.xml);
    trackBooking(Number(child(parseXml(await post.text()), 'bookingid').text));

    // Expected: application/xml or text/xml. Actual: the body is XML, the label says HTML.
    for (const response of [get, post]) {
      expect(response.status()).toBe(200);
      expect(await response.text()).toMatch(/^<\?xml/);
      expect(response.headers()['content-type']).toBe('text/html; charset=utf-8');
    }
  });
});
