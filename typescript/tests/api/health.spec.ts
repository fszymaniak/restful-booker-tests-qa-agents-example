import { expect, test } from '../../src/api/fixtures.ts';

test('GET /ping answers 201 Created', {
  tag: '@smoke',
  annotation: { type: 'note', description: 'Documented: 201 is unusual for a GET, but that is the contract.' },
}, async ({ api }) => {
  const response = await api.ping();

  expect(response.status()).toBe(201);
  expect(await response.text()).toBe('Created');
});
