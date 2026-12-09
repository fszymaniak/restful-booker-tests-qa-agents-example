#!/usr/bin/env python3
"""Measures the framework benchmark projects (see README.md).

Runs every (workload, framework, mode) variant round-robin, so drift of the machine spreads
evenly over all variants, and splits each run's wall time into phases using the timestamps the
test process writes (Bench.Timing). Build first: dotnet build Frameworks.slnx -c Release

    python3 bench.py --runs 15 --warmup 2 --out results
"""
import argparse
import json
import os
import platform
import statistics
import subprocess
import sys
import tempfile
import time
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent
TICKS_PER_SECOND = 10_000_000
EPOCH_TICKS = 621_355_968_000_000_000  # .NET ticks at 1970-01-01

# Comparable across frameworks: where the time goes from launch to exit.
PHASES = [
    ("before", "launch until the first test starts"),
    ("execution", "first test start until last test end"),
    ("after", "last test end until the command returns (reporting, exit)"),
]
# Not comparable across frameworks: xUnit v3 runs the tests in its own process below the
# VSTest testhost, NUnit inside the testhost, so "process start" means a different process.
DETAIL = [
    ("cli", "launch until the process that runs the tests starts (for exe: none, the binary is that process)"),
    ("host", "that process start until the test assembly is initialised"),
    ("discovery", "until the first test starts"),
]


RUNNERS = {
    "vstest": "dotnet test with VSTest (the default)",
    "mtp": "dotnet test with Microsoft.Testing.Platform (opted in by mtp/global.json)",
    "exe": "the test binary run directly, on Microsoft.Testing.Platform",
}


def command(framework: str, workload: str, runner: str, mode: str, configuration: str) -> tuple[list[str], Path]:
    """The command line and working directory of one variant."""
    project = f"Bench.{framework}.{workload}.{'VSTest' if runner == 'vstest' else 'MTP'}"
    settings = str(ROOT / f"{mode}.runsettings")
    # Same limit, each framework's own switch under MTP. Under VSTest every framework reads the runsettings.
    workers = {"seq": "1", "par4": "4"}[mode]
    limit = {
        "XUnit": ["--max-threads", workers],
        "TUnit": ["--maximum-parallel-tests", workers],
    }.get(framework, ["--settings", settings])
    if runner == "vstest":
        return ["dotnet", "test", str(ROOT / project), "-c", configuration, "--no-build", "--settings", settings], ROOT
    if runner == "mtp":
        return ["dotnet", "test", "--project", str(ROOT / project), "-c", configuration, "--no-build", *limit], ROOT / "mtp"
    return [str(ROOT / project / "bin" / configuration / "net10.0" / project), *limit], ROOT


def run_once(framework: str, workload: str, runner: str, mode: str, configuration: str) -> dict:
    with tempfile.TemporaryDirectory() as tmp:
        timing_file = Path(tmp) / "timing.json"
        # Telemetry off for every variant: MTP-based frameworks otherwise call home during the run.
        env = dict(os.environ, BENCH_TIMING_FILE=str(timing_file),
                   TESTINGPLATFORM_TELEMETRY_OPTOUT="1", DOTNET_CLI_TELEMETRY_OPTOUT="1")
        launch = time.time()
        start = time.perf_counter()
        args, cwd = command(framework, workload, runner, mode, configuration)
        result = subprocess.run(args, env=env, cwd=cwd,
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, check=False)
        total = time.perf_counter() - start
        if result.returncode != 0 or not timing_file.exists():
            sys.exit(f"{framework} {workload} {runner} {mode} failed with exit code {result.returncode}:\n{result.stdout[-3000:]}")
        t = json.loads(timing_file.read_text())

    def seconds(ticks: int) -> float:
        return (ticks - EPOCH_TICKS) / TICKS_PER_SECOND

    end = launch + total
    first, last = seconds(t["firstTestStart"]), seconds(t["lastTestEnd"])
    return {
        "total": total,
        "before": first - launch,
        "execution": last - first,
        "after": end - last,
        "cli": seconds(t["processStart"]) - launch,
        "host": seconds(t["assemblyLoaded"]) - seconds(t["processStart"]),
        "discovery": first - seconds(t["assemblyLoaded"]),
        "tests": t["tests"],
    }


def summary(values: list[float]) -> dict:
    q = statistics.quantiles(values, n=4) if len(values) > 1 else [values[0]] * 3
    return {"median": statistics.median(values), "q1": q[0], "q3": q[2], "min": min(values), "max": max(values)}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--runs", type=int, default=15)
    parser.add_argument("--warmup", type=int, default=2)
    parser.add_argument("--frameworks", default="NUnit,XUnit,MSTest,TUnit")
    parser.add_argument("--workloads", default="Overhead,Latency")
    parser.add_argument("--runners", default="vstest,mtp,exe")
    parser.add_argument("--modes", default="seq,par4")
    parser.add_argument("--configuration", default="Release")
    parser.add_argument("--out", default="results")
    args = parser.parse_args()

    # A framework that has no build for a runner (TUnit: no VSTest) is skipped for it.
    variants = [(w, f, r, m) for w in args.workloads.split(",") for f in args.frameworks.split(",")
                for r in args.runners.split(",") for m in args.modes.split(",")
                if (ROOT / f"Bench.{f}.{w}.{'VSTest' if r == 'vstest' else 'MTP'}").is_dir()]
    samples: dict[tuple, list[dict]] = {v: [] for v in variants}
    rounds = args.warmup + args.runs
    for r in range(rounds):
        # Rotate the order every round, so no variant always runs first or last.
        order = variants[r % len(variants):] + variants[:r % len(variants)]
        label = "warm-up" if r < args.warmup else f"run {r - args.warmup + 1}/{args.runs}"
        for (w, f, rn, m) in order:
            sample = run_once(f, w, rn, m, args.configuration)
            if r >= args.warmup:
                samples[(w, f, rn, m)].append(sample)
            print(f"{label:>10}  {w:<9} {f:<6} {rn:<6} {m:<5} total {sample['total']:.2f}s  execution {sample['execution']:.2f}s", flush=True)

    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    meta = {
        "date": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "machine": platform.platform(),
        "cpus": os.cpu_count(),
        "dotnet": subprocess.run(["dotnet", "--version"], capture_output=True, text=True, check=False).stdout.strip(),
        "commit": subprocess.run(["git", "rev-parse", "--short", "HEAD"], capture_output=True, text=True, check=False, cwd=ROOT).stdout.strip(),
        "runs": args.runs,
        "warmup": args.warmup,
    }
    results = [{"workload": w, "framework": f, "runner": rn, "mode": m, "samples": s,
                "summary": {k: summary([x[k] for x in s]) for k in ["total"] + [p for p, _ in PHASES + DETAIL]}}
               for (w, f, rn, m), s in samples.items()]
    (out / "results.json").write_text(json.dumps({"meta": meta, "results": results}, indent=2))
    report = markdown(meta, results)
    (out / "report.md").write_text(report)
    if os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as f:
            f.write(report)
    print()
    print(report)


def markdown(meta: dict, results: list[dict]) -> str:
    def cell(s: dict) -> str:
        return f"{s['median']:.2f} ({s['q1']:.2f}–{s['q3']:.2f})"

    def table(keys: list[tuple[str, str]], spread: bool) -> list[str]:
        rows = ["| Framework | Runner | Mode | " + " | ".join(k for k, _ in keys) + (" | Spread of total |" if spread else " |"),
                "|---|---|---|" + "---|" * (len(keys) + (1 if spread else 0))]
        for r in (r for r in results if r["workload"] == workload):
            s = r["summary"]
            row = f"| {r['framework']} | {r['runner']} | {r['mode']} | " + " | ".join(cell(s[k]) for k, _ in keys)
            if spread:
                row += f" | {(s['total']['q3'] - s['total']['q1']) / s['total']['median'] * 100:.0f}%"
            rows.append(row + " |")
        return rows

    # Latency: 100 tests x 50 ms = 5 s of waiting. With w workers nothing can finish before 5/w s;
    # handing out whole classes (10 tests) to 4 workers takes 3 waves, 1.5 s. Allow 25% above that.
    bounds = {"seq": (5.0, 6.25), "par4": (1.25, 1.875)}
    checks = []
    for r in results:
        if r["workload"] == "Latency" and r["mode"] in bounds:
            got, (low, high) = r["summary"]["execution"]["median"], bounds[r["mode"]]
            ok = low <= got <= high
            checks.append(f"{'✅' if ok else '❌'} {r['framework']} {r['runner']} {r['mode']}: execution {got:.2f}s, expected {low:.2f}–{high:.2f}s")

    lines = ["# Test framework benchmark", "",
             f"{meta['runs']} runs after {meta['warmup']} warm-up rounds, variants round-robin. "
             f"Median in seconds, interquartile range in brackets. .NET SDK {meta['dotnet']}, "
             f"{meta['cpus']} CPUs, {meta['machine']}, commit `{meta['commit']}`, {meta['date']}.", "",
             "Runners: " + "; ".join(f"**{k}**: {v}" for k, v in RUNNERS.items()) + ".", "",
             "Columns: **total**: wall time from launch to exit; " + "; ".join(f"**{p}**: {d}" for p, d in PHASES) + ".", ""]
    if checks:
        lines += ["**Sanity check** (the parallelism settings took effect): " + "; ".join(checks) + ".", ""]
    for workload in dict.fromkeys(r["workload"] for r in results):
        lines += [f"## {workload}", ""] + table([("total", "")] + PHASES, spread=True) + [""]
        lines += ["<details><summary>Start-up detail (not comparable across frameworks)</summary>", "",
                  "Under VSTest, xUnit v3 runs the tests in a separate process below the testhost, NUnit inside the testhost. "
                  "Under MTP the test binary is the process. "
                  + "; ".join(f"**{p}**: {d}" for p, d in DETAIL) + ".", ""]
        lines += table(DETAIL, spread=False) + ["", "</details>", ""]
    return "\n".join(lines)


if __name__ == "__main__":
    main()
