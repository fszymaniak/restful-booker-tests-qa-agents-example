import type { APIRequestContext, APIResponse } from '@playwright/test';
import type { z } from 'zod';
import { Booking, CreatedBooking, TokenResponse } from './schemas.ts';

export interface Credentials {
  username: string;
  password: string;
}

/** How a write request authenticates: the cookie token from POST /auth, or HTTP basic auth. */
export type Auth = { token: string } | { basic: Credentials };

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

  getBookingIds(filter: Partial<Record<'firstname' | 'lastname' | 'checkin' | 'checkout', string>> = {}): Promise<APIResponse> {
    return this.request.get('/booking', { params: filter });
  }

  getBooking(id: number): Promise<APIResponse> {
    return this.request.get(`/booking/${id}`);
  }

  createBooking(booking: Booking): Promise<APIResponse> {
    return this.request.post('/booking', { data: booking });
  }

  async createBookingOrFail(booking: Booking): Promise<CreatedBooking> {
    return read(CreatedBooking, await this.createBooking(booking));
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
