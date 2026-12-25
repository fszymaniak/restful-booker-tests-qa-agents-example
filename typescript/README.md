# TypeScript suites

TypeScript 7, Playwright Test 1.66 (API and UI in one runner), zod for response contracts, Faker for test data.

```
typescript/
├── playwright.config.ts   # two projects: api (no browser) and ui (Chromium)
├── tsconfig.json          # strict type checking only; Playwright transpiles the files itself
├── .nvmrc                 # Node version used in CI
├── src/
│   ├── settings.ts        # environment variables with public defaults (same names as the .NET suites)
│   ├── test-data.ts       # unique tags, random names, future stays
│   ├── known-bug.ts       # knownBug(issue): @known-bug tag + link to the issue in the report
│   ├── api/               # client over APIRequestContext, zod schemas, minimal XML, fixtures with clean-up
│   └── ui/                # page objects: home, reservation, admin (login, rooms, inbox)
└── tests/
    ├── api/
    └── ui/
```

## Running locally

Prerequisites: Node.js 22 or later.

```bash
cd typescript
npm ci
npx playwright install chromium   # once, for the UI project
npm test
```

By default the tests use the public demos. To test the local containers instead (recommended; this is what CI does):

```bash
docker compose -f ../sut/docker-compose.yml up -d --wait
RESTFUL_BOOKER_API_URL=http://localhost:3001 RESTFUL_BOOKER_UI_URL=http://localhost:8080 npm test
```

Run one suite or a slice of it:

```bash
npm run test:api                         # or: npx playwright test --project=api
npm run test:ui
npm run test:smoke                       # --grep @smoke
npm run test:no-known-bugs               # --grep-invert @known-bug
npx playwright test --grep @known-bug    # only the bug pins
npx playwright test --project=ui --headed   # watch the browser
npm run report                           # open the last HTML report
npm run typecheck
```

## Tags

| Tag | Meaning |
|---|---|
| project `api` / `ui` | which suite |
| `@smoke` | small, fast set covering the main happy paths |
| `@e2e` | end-to-end flows across pages: booking a room, admin rooms, contact message to the admin inbox |
| `@known-bug` | pins a known defect; the report links its issue. See [../docs/known-bugs.md](../docs/known-bugs.md) |

## Configuration

Same variables and defaults as the .NET suites:

| Variable | Default |
|---|---|
| `RESTFUL_BOOKER_API_URL` | `https://restful-booker.herokuapp.com` |
| `RESTFUL_BOOKER_UI_URL` | `https://automationintesting.online` |
| `RESTFUL_BOOKER_API_USERNAME` / `_PASSWORD` | `admin` / `password123` (public demo credentials) |
| `RESTFUL_BOOKER_UI_USERNAME` / `_PASSWORD` | `admin` / `password` (public demo credentials) |

## Design notes

- **Contract checks for free.** Every JSON body the tests read goes through a strict zod schema (`src/api/schemas.ts`): an unknown, missing or retyped field fails the test with the full list of violations and the raw body.
- **Raw responses.** The API client returns Playwright's `APIResponse`, so tests assert status codes and plain-text bodies (`Created`, `Forbidden`, `Not Found`) as they are.
- **No side effects on refusal.** A refused delete is followed by a read that shows the booking is unchanged.
- **Isolation on shared data.** Bookings and contact messages carry a unique tag (`Qa` + 8 hex chars). The `createBooking` fixture deletes what a test created; clean-up never fails or masks a test.
- **No retries.** A test that passes only on a second try is a failure worth seeing, not hiding. Traces and screenshots are kept for failed tests and uploaded by CI.
- **Parallel but polite.** API tests run 4 at a time, UI tests 2 at a time.
