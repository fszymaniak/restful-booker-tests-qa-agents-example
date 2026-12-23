import { defineConfig, devices } from '@playwright/test';
import { settings } from './src/settings.ts';

const ci = process.env.CI !== undefined;

export default defineConfig({
  outputDir: 'test-results',
  fullyParallel: true,
  forbidOnly: ci,
  // No retries: a test that only passes on the second try is reported as failed, not hidden.
  retries: 0,
  workers: 4,
  timeout: 30_000,
  expect: { timeout: 10_000 },
  reporter: ci
    ? [['github'], ['list'], ['html', { open: 'never' }], ['junit', { outputFile: 'test-results/junit.xml' }]]
    : [['list'], ['html', { open: 'never' }]],
  use: {
    trace: 'retain-on-failure',
  },
  projects: [
    {
      name: 'api',
      testDir: 'tests/api',
      use: {
        baseURL: settings.apiBaseUrl,
        // Without an Accept header, POST /booking answers 418 (known bug #14).
        extraHTTPHeaders: { Accept: 'application/json' },
      },
    },
    {
      name: 'ui',
      testDir: 'tests/ui',
      // Shared public demo: keep the load polite.
      workers: 2,
      use: {
        ...devices['Desktop Chrome'],
        baseURL: settings.uiBaseUrl,
        locale: 'en-GB',
        viewport: { width: 1366, height: 900 },
        actionTimeout: 15_000,
        navigationTimeout: 15_000,
        screenshot: 'only-on-failure',
      },
    },
  ],
});
