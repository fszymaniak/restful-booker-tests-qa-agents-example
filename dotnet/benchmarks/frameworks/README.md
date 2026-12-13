# Test framework benchmark

Do .NET test frameworks differ in speed when the tests themselves cost nothing, and when they wait on I/O? This folder measures it with the same tests in every framework, generated from one template.

## What is measured

| Workload | Tests | Isolates |
|---|---|---|
| **Overhead** | 1000 tests (50 classes × 20) that do nothing but one Shouldly assertion | the framework's own cost: start-up, discovery, per-test lifecycle, reporting |
| **Latency** | 100 tests (10 classes × 10) that each `await Task.Delay(50)` | the parallelism model, with deterministic "I/O" and no system under test |
| **Api** | 16 real API tests (4 classes × 4: auth, create, update, filter) against the local restful-booker container | whether any of it matters for a real integration suite |

Each workload runs in two modes, with the same limit for every framework (`*.runsettings`):

- `seq`: one worker;
- `par4`: test classes in parallel, at most 4 at a time.

For Latency, 100 tests × 50 ms is 5 s of waiting. With 4 workers nothing can finish before 1.25 s. A framework that hands out whole classes needs 3 waves of 10 × 50 ms, which is 1.5 s. The report checks every variant against these bounds (plus 25% slack), which proves the limit took effect.

The Api test bodies live once in `Bench.Api.Scenarios` and every framework calls the same methods, so only the framework around them differs. Each scenario deletes what it creates, so the in-memory store does not grow from run to run. Start the container first (`docker compose -f sut/docker-compose.yml up -d --wait restful-booker`) and set `RESTFUL_BOOKER_API_URL=http://localhost:3001`.

## How it is measured

- **Same instrumentation everywhere.** `Bench.Timing` records four timestamps inside the process that runs the tests: process start, test assembly initialised (module initializer), first test started, last test finished. The script records the launch time and wall time of `dotnet test` around it.
- **Comparable phases.** `before` (launch until the first test), `execution` and `after` (last test until `dotnet test` returns) mean the same thing in every framework. The finer split of `before` does not: xUnit v3 runs the tests in its own process below the VSTest testhost, while NUnit runs them inside the testhost. The report keeps that split collapsed, with this caveat.
- **Noise control.** Builds happen once (`--no-build`). Warm-up rounds are discarded. Variants run round-robin with the order rotated each round, so drift of the machine spreads evenly. The report gives the median and the interquartile range; a difference smaller than the spread is not a result.
- **Four frameworks.** NUnit 4, xUnit v3, MSTest 4 and TUnit, with the same test bodies and Shouldly assertions. TUnit runs every test in parallel by default; a `[NotInParallel("ClassNN")]` key per class keeps the tests of a class sequential, as in the others. It still hands out single tests rather than whole classes, so it can beat the 1.5 s of class waves. TUnit exists only on MTP, so it has no `vstest` variant.
- **Three runners.** Every framework runs three ways:

  | Runner | How |
  |---|---|
  | `vstest` | `dotnet test` with VSTest, the SDK default |
  | `mtp` | `dotnet test` with Microsoft.Testing.Platform, opted in by [`mtp/global.json`](mtp/global.json): the script runs it from that folder |
  | `exe` | the test binary run directly, on Microsoft.Testing.Platform |

  Each framework is built twice, as `*.VSTest` and `*.MTP` projects, because the .NET 10 SDK refuses to run an MTP application through VSTest. Two details matter: xunit.v3 must have MTP switched off for VSTest, and switched on explicitly (`UseMicrosoftTestingPlatformRunner`) for the binary to use MTP when run directly; without it, it falls back to xUnit's own console runner.
- **Same limit, each framework's own switch.** Under VSTest every framework reads the runsettings. Under MTP, NUnit and MSTest still read them (`--settings`), xUnit takes `--max-threads` and TUnit `--maximum-parallel-tests`. The Latency sanity check proves that each one took effect.
- **Telemetry off.** Microsoft.Testing.Platform-based frameworks send telemetry during the run. The script sets `TESTINGPLATFORM_TELEMETRY_OPTOUT` and `DOTNET_CLI_TELEMETRY_OPTOUT` for every variant, so no run waits on the network.

## Run it

```bash
cd dotnet/benchmarks/frameworks
python3 generate.py                     # only after changing the template
dotnet build Frameworks.slnx -c Release
python3 bench.py --runs 15 --warmup 2 --out results
```

`results/report.md` holds the tables, `results/results.json` every sample. Options: `--frameworks NUnit,XUnit,MSTest,TUnit`, `--workloads Overhead,Latency`, `--runners vstest,mtp,exe`, `--modes seq,par4`.

The [benchmark workflow](../../../.github/workflows/dotnet-benchmark.yml) runs the same on a GitHub runner on demand. Compare variants only within one run: runners differ from run to run.

## Assertion libraries

The other axis is compared by failure message rather than time: see [../assertions/README.md](../assertions/README.md).
