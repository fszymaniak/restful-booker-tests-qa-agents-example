/**
 * Everything environment-specific, read from environment variables with public defaults,
 * so the same tests run locally, in CI and against a self-hosted copy of the apps.
 * The variable names are the same as in the .NET suites.
 */
function env(name: string, fallback: string): string {
  const value = process.env[name];
  return value !== undefined && value.length > 0 ? value : fallback;
}

/** Without a trailing slash, so `${apiBaseUrl}/booking` and Playwright's baseURL both work. */
function url(name: string, fallback: string): string {
  return env(name, fallback).replace(/\/+$/, '');
}

export const settings = {
  apiBaseUrl: url('RESTFUL_BOOKER_API_URL', 'https://restful-booker.herokuapp.com'),
  uiBaseUrl: url('RESTFUL_BOOKER_UI_URL', 'https://automationintesting.online'),
  // Public demo credentials, documented by the apps themselves; not secrets.
  api: {
    username: env('RESTFUL_BOOKER_API_USERNAME', 'admin'),
    password: env('RESTFUL_BOOKER_API_PASSWORD', 'password123'),
  },
  ui: {
    username: env('RESTFUL_BOOKER_UI_USERNAME', 'admin'),
    password: env('RESTFUL_BOOKER_UI_PASSWORD', 'password'),
  },
} as const;
