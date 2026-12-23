import { randomUUID } from 'node:crypto';
import { faker } from '@faker-js/faker';

/** Random but valid test data. Every value that identifies a record carries a unique tag, so tests on a shared instance never see each other's data. */

/** A short unique token, e.g. "Qa7f3c2a1b". */
export function uniqueTag(): string {
  return 'Qa' + randomUUID().replaceAll('-', '').slice(0, 8);
}

export function firstName(): string {
  return faker.person.firstName();
}

export function email(): string {
  return faker.internet.email({ provider: 'example.com' });
}

/** UK-style phone of 11+ digits, as both demo apps require. */
export function phone(): string {
  return '07' + faker.string.numeric(9);
}

export function sentence(minLength = 20): string {
  let text = faker.lorem.sentence(8);
  while (text.length < minLength) {
    text += ' ' + faker.lorem.sentence(4);
  }
  return text;
}

/** yyyy-MM-dd, the date format of both apps. */
export function isoDate(date: Date): string {
  return date.toISOString().slice(0, 10);
}

/** Parses yyyy-MM-dd as midnight UTC, the inverse of isoDate. */
export function parseIsoDate(value: string): Date {
  return new Date(`${value}T00:00:00Z`);
}

/** The yyyy-MM-dd date `days` away from another yyyy-MM-dd date. */
export function shiftIsoDate(value: string, days: number): string {
  return isoDate(addDays(parseIsoDate(value), days));
}

export function addDays(date: Date, days: number): Date {
  const result = new Date(date);
  result.setUTCDate(result.getUTCDate() + days);
  return result;
}

/** A random stay far in the future, so it rarely collides with other users' bookings. */
export function futureStay(nights = 2): { checkin: Date; checkout: Date } {
  const today = new Date(new Date().toISOString().slice(0, 10));
  const checkin = addDays(today, faker.number.int({ min: 400, max: 3000 }));
  return { checkin, checkout: addDays(checkin, nights) };
}
