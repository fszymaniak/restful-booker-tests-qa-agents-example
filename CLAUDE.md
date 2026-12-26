# Rules for Claude in this repository

Automated API and UI tests for two third-party demos: the restful-booker API and the restful-booker-platform UI. We test them; we cannot change them. The README explains the layout; each stack has its own README (`dotnet/README.md`, `typescript/README.md`).

## Tests

- Run against the local containers from `sut/docker-compose.yml` (`docker compose -f sut/docker-compose.yml up -d --wait`). The public demos are shared and reset often; use them only to check whether upstream changed or fixed a known bug.
- Every test creates its own uniquely named data and never relies on fixed ids.
- A test asserts the current behaviour of the system under test. When that behaviour is a known bug, the test pins the wrong behaviour and carries `[KnownBug(Issues.X)]` (.NET) or the `@known-bug` tag (TypeScript). See `docs/known-bugs.md`. A red known-bug test means upstream fixed it; do not "fix" the test to green without saying so.
- Never skip, ignore, quarantine or delete a test to get a green run, and never weaken an assertion.
- A new bug found in a system under test is reported to the owner first; it becomes a `known-bug` issue only with their ok. Issues and pull requests share numbering.

## .NET (`dotnet/`)

- Build with `dotnet build RestfulBooker.slnx -c Release`. Warnings are errors (`TreatWarningsAsErrors`, latest-recommended analyzers, NUnit.Analyzers).
- NUnit + Shouldly. Use the helpers in `tests/RestfulBooker.Api.Tests/Infrastructure` (`ApiTestBase`, `BookingBuilder`, `Issues`).
- Mutation testing measures the suites: `tools/RestfulBooker.MutationRunner`, described in `dotnet/README.md`. Do not change the mutant catalogs or the runner to improve a score.

## Agents

- `.claude/agents/mutation-gap-hunter.md` runs the mutation testing and closes the gaps it finds. Every test it adds must kill a named mutant or reproduce a real bug.
- `.claude/agents/gap-hunt-reviewer.md` reviews the gap hunter's pull requests: it replays every claimed kill on the base and the head, checks that the measurement was not touched and no assertion was weakened, and gives a verdict. It does not fix, approve or merge; the owner still reviews.

## Pull requests

- One small, focused change per pull request. The owner reviews and merges (merge commit, not squash); never merge.
- CI: `.github/workflows/dotnet-tests.yml` and `typescript-tests.yml` run on pull requests that touch their folder. `dotnet-mutation.yml` runs on demand only.
