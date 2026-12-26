# .NET suites

C# 14 / .NET 10, NUnit 4, Playwright for .NET, Shouldly.

```
dotnet/
├── RestfulBooker.slnx
├── global.json                    # pins the SDK band (10.0.1xx, roll forward)
├── Directory.Build.props          # shared settings: nullable, warnings as errors, analyzers
├── Directory.Packages.props       # central package versions
├── src/
│   └── RestfulBooker.Api.Client/  # typed HttpClient wrapper for the restful-booker API
└── tests/
    ├── RestfulBooker.Tests.Common/  # settings, test data (Bogus), [KnownBug] attribute
    ├── RestfulBooker.Api.Tests/     # API tests
    └── RestfulBooker.Ui.Tests/      # Playwright UI tests with page objects
```

## Running locally

Prerequisites: .NET SDK 10.0.100 or later, and PowerShell (`pwsh`) for the one-time browser install.

```bash
cd dotnet
dotnet build
pwsh tests/RestfulBooker.Ui.Tests/bin/Debug/net10.0/playwright.ps1 install chromium   # once
dotnet test
```

By default the tests use the public demos. To test the local containers instead (recommended; this is what CI does):

```bash
docker compose -f ../sut/docker-compose.yml up -d --wait
RESTFUL_BOOKER_API_URL=http://localhost:3001 RESTFUL_BOOKER_UI_URL=http://localhost:8080 dotnet test
```

Run one suite or a slice of it:

```bash
dotnet test tests/RestfulBooker.Api.Tests
dotnet test tests/RestfulBooker.Ui.Tests
dotnet test --filter TestCategory=Smoke         # fast confidence check
dotnet test --filter TestCategory!=KnownBug     # only behaviour that is correct today
dotnet test --filter TestCategory=KnownBug      # only the bug pins
```

Watch the browser while debugging:

```bash
dotnet test tests/RestfulBooker.Ui.Tests -- Playwright.LaunchOptions.Headless=false
```

## Categories

| Category | Meaning |
|---|---|
| `Api` / `Ui` | which suite |
| `Unit` | no network; checks the test infrastructure itself (e.g. that JSON reads really are strict) |
| `Smoke` | small, fast set covering the main happy paths |
| `E2E` | crosses features (e.g. a contact message checked in the admin inbox) |
| `KnownBug` | pins a known defect; see [../docs/known-bugs.md](../docs/known-bugs.md) |

## Configuration

All settings have public defaults and can be overridden with environment variables, e.g. to test a local copy of the apps:

| Variable | Default |
|---|---|
| `RESTFUL_BOOKER_API_URL` | `https://restful-booker.herokuapp.com/` |
| `RESTFUL_BOOKER_UI_URL` | `https://automationintesting.online/` |
| `RESTFUL_BOOKER_API_USERNAME` / `_PASSWORD` | `admin` / `password123` (public demo credentials) |
| `RESTFUL_BOOKER_UI_USERNAME` / `_PASSWORD` | `admin` / `password` (public demo credentials) |

## Design notes

- **Contract checks for free.** Responses are read with strict JSON options: case-sensitive names, no numbers in strings, no unknown or missing fields, no nulls in non-nullable fields. A drifted response fails the test that reads it; `ContractStrictnessTests` proves each of these rules.
- **No side effects on refusal.** Every rejected write (403, 400) is followed by a read that shows the booking is unchanged; `WriteAuthorizationTests` covers PUT, PATCH and DELETE against seven kinds of bad authentication.
- **Raw access where it matters.** The client returns status and body for every call, and has `SendRawAsync` for XML, URL-encoded and malformed payloads; several endpoints answer with plain text instead of JSON.
- **Isolation on shared data.** Bookings and admin rooms get a unique name (`Qa` + 8 hex chars), so tests only ever see their own data. Created bookings, rooms and inbox messages are deleted after the test; clean-up never fails or masks a test.
- **Parallel but polite.** API fixtures run 4 at a time, UI fixtures 2 at a time.
- **Failure evidence.** UI tests record a Playwright trace and keep it only when the test fails; CI uploads it as an artifact.

## Mutation testing

Coverage says which code a test touches; it does not say whether the test would notice a defect. Mutation testing does: plant a defect, run the tests, and see whether any test fails. The systems under test are not ours, so the defects are planted in the *responses the tests see* (issue #13, option B):

- **API suite:** a `DelegatingHandler` (`MutationHandler`) in front of the `HttpClient` rewrites the matching response.
- **UI suite:** `Context.RouteAsync("**/ui-api/**")` fetches the real response and fulfils the page with a rewritten one.

Each mutant is one small, realistic defect: a wrong price, a dropped field, a 404 turned into 200, a refused booking, an inbox that comes back empty, and also "fixes" of the known bugs, so the `KnownBug` tests prove they would notice a fix. They live in [`Mutants.cs`](tests/RestfulBooker.Tests.Common/Mutation/Mutants.cs) and are chosen with the `RB_MUTANT` environment variable; without it the tests run unchanged.

The runner checks that the suite is green first, then runs it once per mutant and reports *killed* (at least one test failed), *survived* (none did) or *error*:

```bash
dotnet build RestfulBooker.slnx -c Release
dotnet run --project tools/RestfulBooker.MutationRunner -c Release --no-build -- --suite api
dotnet run --project tools/RestfulBooker.MutationRunner -c Release --no-build -- --mutant api-get-price --mutant ui-room-price
```

Results go to `mutation-results/` (`report.md`, `report.json`, a TRX and a log per run). A survivor is a defect the suite would let through: write the test that kills it, or record why it does not matter. Run against the local containers: a mutant run on the public demos would mix planted defects with real ones.

### Generated mutants

The hand-written catalog is biased: it was written by someone who knows the tests. `--generated` takes that choice away. The baseline run records every response (`RB_RECORD`): for the API suite every response the `HttpClient` receives, for the UI suite every `/ui-api/*` response the browser receives. For each method, path template and status seen, every JSON field then gets every operator that fits its type:

| Category | Operators | Meaning |
|---|---|---|
| value | string `+x`, ISO date `+1 day`, number `+1`, bool flipped; arrays: first / last dropped, emptied, first duplicated; plain-text body `+x` | The response stays schema-valid, only the data is wrong. **This is the honest score.** |
| shape | field dropped, JSON served as `text/plain` | The contract is broken; the strict JSON options kill these for free. |
| status | a neighbouring code (200↔201, 403→401, 404→400, 409→400, 500→503, …) | |

The mutant id is the whole recipe (`gen GET /booking/{id} 200 $.bookingdates.checkin date+1`), so a survivor can be replayed with `--mutant "<id>"`. XML bodies only get status mutants. UI ids keep named path segments and only turn numeric ones into `{id}` (`gen GET /ui-api/report/room/{id} 200 $[*].title str+x`); a UI mutant is planted with the same `**/ui-api/**` route as the hand-written ones.

```bash
dotnet run --project tools/RestfulBooker.MutationRunner -c Release --no-build -- --generated               # API suite
dotnet run --project tools/RestfulBooker.MutationRunner -c Release --no-build -- --generated --suite ui    # UI suite
```

A generated UI id given with `--mutant` selects the UI suite on its own. The UI catalog has around 180 mutants, so a full run takes about 1.5 hours. Watch out for false kills there: the reservation tests book random dates in the first room and never cancel them, so over a long run the calendar fills up and a reservation test fails for a date clash, not for the mutant. Recreate the containers every 15 mutants or so (`docker compose -f sut/docker-compose.yml down` and `up`), and replay a mutant that only a reservation test killed on fresh containers before you trust the kill.

Limits: the hand-written mutants flatter the suite (use `--generated`); a UI response mutant only reaches what the browser fetches from `/ui-api`, not what the site renders on the server; and a response mutant cannot plant a defect the client never sees (for example, a booking stored with the wrong price but echoed correctly is only caught by a test that reads it back).

## CI

[`.github/workflows/dotnet-tests.yml`](../.github/workflows/dotnet-tests.yml) runs on pushes and pull requests that touch `dotnet/` or `sut/`, and on demand. Pushes and pull requests test the local containers from `sut/`. On demand you can pick the target (local / public), the suite (all / api / ui) and a test filter; run it with `target: public` to find out whether upstream fixed a known bug. If a local run fails, the job prints the container logs. Each job publishes a test summary on the run page and uploads TRX results; the UI job also uploads Playwright traces of failed tests.

[`.github/workflows/dotnet-mutation.yml`](../.github/workflows/dotnet-mutation.yml) runs the mutation testing on demand only (mode hand-written / generated, suite, optional mutant ids, and whether survivors fail the run); it always uses the local containers and uploads `mutation-results`.
