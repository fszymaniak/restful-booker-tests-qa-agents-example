import { faker } from '@faker-js/faker';
import type { Booking } from './schemas.ts';
import { firstName, futureStay, isoDate, uniqueTag } from '../test-data.ts';

/** A valid booking. The last name carries a unique tag, so filtering by it finds only this booking. */
export function validBooking(overrides: Partial<Booking> = {}): Booking {
  const { checkin, checkout } = futureStay(3);
  return {
    firstname: firstName(),
    lastname: uniqueTag(),
    totalprice: faker.number.int({ min: 50, max: 999 }),
    depositpaid: true,
    bookingdates: { checkin: isoDate(checkin), checkout: isoDate(checkout) },
    additionalneeds: 'Breakfast',
    ...overrides,
  };
}
