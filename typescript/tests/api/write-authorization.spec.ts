import type { APIResponse } from '@playwright/test';
import { expect, test } from '../../src/api/fixtures.ts';
import type { Auth, RestfulBookerApi } from '../../src/api/client.ts';
import { validBooking } from '../../src/api/booking-builder.ts';

/**
 * Every write endpoint × every way of failing authentication: the answer must be 403 Forbidden
 * and the stored booking must not change (a refused write has no side effects).
 */

interface Write {
  name: string;
  send: (api: RestfulBookerApi, id: number, auth: Auth | undefined) => Promise<APIResponse>;
}

const writes: Write[] = [
  { name: 'PUT', send: (api, id, auth) => api.updateBooking(id, validBooking(), auth) },
  { name: 'PATCH', send: (api, id, auth) => api.partialUpdateBooking(id, { firstname: 'Intruder' }, auth) },
  { name: 'DELETE', send: (api, id, auth) => api.deleteBooking(id, auth) },
];

const badAuths: { name: string; auth: Auth | undefined }[] = [
  { name: 'no auth', auth: undefined },
  { name: 'an invalid token', auth: { token: 'invalid-token' } },
  { name: 'an empty token', auth: { token: '' } },
  { name: 'a wrong basic password', auth: { basic: { username: 'admin', password: 'wrong' } } },
  { name: 'basic auth without a password', auth: { authorization: 'Basic YWRtaW4=' } },
  { name: 'malformed basic auth', auth: { authorization: 'Basic !!!not-base64' } },
  { name: 'a bearer token instead of the cookie', auth: { authorization: 'Bearer abc123' } },
];

for (const write of writes) {
  test.describe(`${write.name} /booking/:id`, () => {
    for (const { name, auth } of badAuths) {
      test(`with ${name}, returns 403 and keeps the booking`, async ({ api, createBooking }) => {
        const booking = validBooking();
        const { bookingid } = await createBooking(booking);

        const response = await write.send(api, bookingid, auth);

        expect(response.status()).toBe(403);
        expect(await response.text()).toBe('Forbidden');
        expect(await api.bookingOrFail(bookingid)).toEqual(booking);
      });
    }
  });
}
