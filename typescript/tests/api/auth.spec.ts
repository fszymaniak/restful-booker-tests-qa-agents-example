import { expect, test } from '../../src/api/fixtures.ts';
import { read } from '../../src/api/client.ts';
import { BadCredentialsResponse, TokenResponse } from '../../src/api/schemas.ts';
import { validBooking } from '../../src/api/booking-builder.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

test.describe('POST /auth', () => {
  test('valid credentials return a token', { tag: '@smoke' }, async ({ api, admin }) => {
    const response = await api.createToken(admin);

    expect(response.status()).toBe(200);
    expect((await read(TokenResponse, response)).token).not.toBe('');
  });

  test('two logins in a row return different tokens', async ({ api, admin }) => {
    const first = await api.token(admin);
    const second = await api.token(admin);

    expect(second).not.toBe(first);
  });

  test('the token authorizes a delete', async ({ api, token, createBooking }) => {
    const { bookingid } = await createBooking(validBooking());

    const response = await api.deleteBooking(bookingid, { token });

    expect(response.status()).toBe(201);
  });

  const badCredentials = [
    { name: 'wrong password', username: 'admin', password: 'wrong-password' },
    { name: 'unknown user', username: 'nobody', password: 'password123' },
    { name: 'empty credentials', username: '', password: '' },
  ];
  for (const { name, username, password } of badCredentials) {
    test(`${name} returns 200 with a reason instead of 401`, knownBug(Issue.BadCredentialsReturn200), async ({ api }) => {
      const response = await api.createToken({ username, password });

      // Expected: 401 Unauthorized. Actual: 200 OK with a "reason" field and no token.
      expect(response.status()).toBe(200);
      expect(await read(BadCredentialsResponse, response)).toEqual({ reason: 'Bad credentials' });
    });
  }
});
