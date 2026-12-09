# Test framework benchmark

Do .NET test frameworks differ in speed when the tests themselves cost nothing, and when they wait on I/O? This folder measures it with the same tests in every framework, generated from one template.

## What is measured

| Workload | Tests | Isolates |
|---|---|---|
| **Overhead** | 1000 tests (50 classes × 20) that do nothing but one Shouldly assertion | the framework's own cost: start-up, discovery, per-test lifecycle, reporting |
| **Latency** | 100 tests (10 classes × 10) that each `await Task.Delay(50)` | the parallelism model, with deterministic "I/O" and no system under test |

Each workload runs in two modes, with the same limit for every framework (`*.runsettings`):

- `seq`: one worker;
- `par4`: test classes in parallel, at most 4 at a time.

For Latency the expected execution times are 5.0 s (`seq`) and 1.5 s (`par4`: 3 waves × 10 tests × 50 ms). Each run checks this, which also proves the settings took effect.

## How it is measured

- **Same instrumentation everywhere.** `Bench.Timing` records four timestamps inside the process that runs the tests: process start, test assembly initialised (module initializer), first test started, last test finished. The script records the launch time and wall time of `dotnet test` around it.
- **Comparable phases.** `before` (launch until the first test), `execution` and `after` (last test until `dotnet test` returns) mean the same thing in every framework. The finer split of `before` does not: xUnit v3 runs the tests in its own process below the VSTest testhost, while NUnit runs them inside the testhost. The report keeps that split collapsed, with this caveat.
- **Noise control.** Builds happen once (`--no-build`). Warm-up rounds are discarded. Variants run round-robin with the order rotated each round, so drift of the machine spreads evenly. The report gives the median and the interquartile range; a difference smaller than the spread is not a result.
- **Three runners.** Every framework runs three ways:

  | Runner | How |
  |---|---|
  | `vstest` | `dotnet test` with VSTest, the SDK default |
  | `mtp` | `dotnet test` with Microsoft.Testing.Platform, opted in by [`mtp/global.json`](mtp/global.json): the script runs it from that folder |
  | `exe` | the test binary run directly, on Microsoft.Testing.Platform |

  Each framework is built twice, as `*.VSTest` and `*.MTP` projects, because the .NET 10 SDK refuses to run an MTP application through VSTest. Two details matter: xunit.v3 must have MTP switched off for VSTest, and switched on explicitly (`UseMicrosoftTestingPlatformRunner`) for the binary to use MTP when run directly; without it, it falls back to xUnit's own console runner.
- **Same limit, each framework's own switch.** NUnit reads the worker count from the runsettings in every runner; xUnit takes it from the runsettings under VSTest and from `--max-threads` under MTP. The Latency sanity check proves that each one took effect.

## Run it

```bash
cd dotnet/benchmarks/frameworks
python3 generate.py                     # only after changing the template
dotnet build Frameworks.slnx -c Release
python3 bench.py --runs 15 --warmup 2 --out results
```

`results/report.md` holds the tables, `results/results.json` every sample. Options: `--frameworks NUnit,XUnit`, `--workloads Overhead,Latency`, `--runners vstest,mtp,exe`, `--modes seq,par4`.

The [benchmark workflow](../../../.github/workflows/dotnet-benchmark.yml) runs the same on a GitHub runner on demand. Compare variants only within one run: runners differ from run to run.

## Planned

MSTest and TUnit; a sample of the real API tests; failure-message quality of Shouldly, FluentAssertions 7 and the NUnit constraints.
