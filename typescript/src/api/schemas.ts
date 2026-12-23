import { z } from 'zod';

/**
 * Response contracts of the restful-booker API. Objects are strict: an unknown, missing,
 * renamed or retyped field fails the test that reads it, so every read is also a contract check.
 */

const isoDate = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'expected yyyy-MM-dd');

export const BookingDates = z.strictObject({
  checkin: isoDate,
  checkout: isoDate,
});

export const Booking = z.strictObject({
  firstname: z.string(),
  lastname: z.string(),
  totalprice: z.number().int(),
  depositpaid: z.boolean(),
  bookingdates: BookingDates,
  additionalneeds: z.string().optional(),
});
export type Booking = z.infer<typeof Booking>;

export const CreatedBooking = z.strictObject({
  bookingid: z.number().int().positive(),
  booking: Booking,
});
export type CreatedBooking = z.infer<typeof CreatedBooking>;

export const BookingIds = z.array(z.strictObject({ bookingid: z.number().int().positive() }));

/** POST /auth answers 200 in both cases: with a token, or with a reason (known bug #11). */
export const TokenResponse = z.strictObject({ token: z.string().min(1) });
export const BadCredentialsResponse = z.strictObject({ reason: z.string() });
