import type { APIRequestContext, APIResponse } from '@playwright/test';
import type { z } from 'zod';
import { Booking, BookingIds, CreatedBooking, TokenResponse } from './schemas.ts';

export type BookingFilter = Partial<Record<'firstname' | 'lastname' | 'checkin' | 'checkout', string>>;

/** The body of PATCH /booking/:id: any subset of the fields, dates replaced as a whole. */
export type BookingPatch = Partial<Booking>;

/** Media types the API reads and answers with. */
export const MediaType = {
  json: 'application/json',
  xml: 'application/xml',
  textXml: 'text/xml',
  form: 'application/x-www-form-urlencoded',
} as const;

export interface Credentials {
  username: string;
  password: string;
}

/**
 * How a write request authenticates: the cookie token from POST /auth, HTTP basic auth,
 * or a raw Authorization header (for malformed or unsupported schemes).
 */
export type Auth = { token: string } | { basic: Credentials } | { authorization: string };

/**
 * Thin client over Playwright's APIRequestContext. Every call returns the raw response,
 * so tests can assert status, headers and plain-text bodies; `read` parses a body against its contract.
 */
export class RestfulBookerApi {
  constructor(private readonly request: APIRequestContext) {}

  ping(): Promise<APIResponse> {
    return this.request.get('/ping');
  }

  createToken(credentials: Credentials): Promise<APIResponse> {
    return this.request.post('/auth', { data: credentials });
  }

  /** A fresh token, or a failed test if the credentials are refused. */
  async token(credentials: Credentials): Promise<string> {
    const response = await this.createToken(credentials);
    return (await read(TokenResponse, response)).token;
  }

  getBookingIds(filter: BookingFilter = {}): Promise<APIResponse> {
    return this.request.get('/booking', { params: filter });
  }

  /** The ids the filter returns, or a failed test if the answer is not 200 with a valid list. */
  async bookingIdsOrFail(filter: BookingFilter = {}): Promise<number[]> {
    const response = await this.getBookingIds(filter);
    if (response.status() !== 200) {
      throw new Error(`GET /booking answered ${response.status()}: ${await response.text()}`);
    }
    return (await read(BookingIds, response)).map(({ bookingid }) => bookingid);
  }

  /** A string id reaches the API as it is, e.g. `abc` or `-1`. */
  getBooking(id: number | string, accept: string = MediaType.json): Promise<APIResponse> {
    return this.request.get(`/booking/${id}`, { headers: { Accept: accept } });
  }

  /** The stored booking, or a failed test if it cannot be read. */
  async bookingOrFail(id: number): Promise<Booking> {
    return read(Booking, await this.getBooking(id));
  }

  createBooking(booking: Booking): Promise<APIResponse> {
    return this.request.post('/booking', { data: booking });
  }

  /** POST /booking with a body sent exactly as given, for other formats and for bodies the Booking type does not allow. */
  createBookingRaw(body: string, contentType: string, accept: string = MediaType.json): Promise<APIResponse> {
    return this.request.post('/booking', { data: body, headers: { 'Content-Type': contentType, Accept: accept } });
  }

  async createBookingOrFail(booking: Booking): Promise<CreatedBooking> {
    return read(CreatedBooking, await this.createBooking(booking));
  }

  updateBooking(id: number, booking: Booking, auth?: Auth): Promise<APIResponse> {
    return this.request.put(`/booking/${id}`, { data: booking, headers: authHeaders(auth) });
  }

  /** PUT with any JSON body, for requests the Booking type does not allow (e.g. missing fields). */
  updateBookingRaw(id: number, body: unknown, auth?: Auth): Promise<APIResponse> {
    return this.request.put(`/booking/${id}`, { data: body, headers: authHeaders(auth) });
  }

  partialUpdateBooking(id: number, patch: BookingPatch, auth?: Auth): Promise<APIResponse> {
    return this.request.patch(`/booking/${id}`, { data: patch, headers: authHeaders(auth) });
  }

  deleteBooking(id: number, auth?: Auth): Promise<APIResponse> {
    return this.request.delete(`/booking/${id}`, { headers: authHeaders(auth) });
  }
}

function authHeaders(auth: Auth | undefined): Record<string, string> {
  if (auth === undefined) {
    return {};
  }
  if ('token' in auth) {
    return { Cookie: `token=${auth.token}` };
  }
  if ('authorization' in auth) {
    return { Authorization: auth.authorization };
  }
  const { username, password } = auth.basic;
  return { Authorization: 'Basic ' + Buffer.from(`${username}:${password}`).toString('base64') };
}

/** Parses a JSON body against its contract; a mismatch fails with the status, the body and every violation. */
export async function read<T extends z.ZodType>(schema: T, response: APIResponse): Promise<z.output<T>> {
  const text = await response.text();
  let json: unknown;
  try {
    json = JSON.parse(text);
  } catch {
    throw new Error(`${response.url()} answered ${response.status()} with a body that is not JSON: ${text}`);
  }
  const result = schema.safeParse(json);
  if (!result.success) {
    throw new Error(`${response.url()} answered ${response.status()} with a body that breaks its contract:\n${result.error.message}\nBody: ${text}`);
  }
  return result.data;
}
