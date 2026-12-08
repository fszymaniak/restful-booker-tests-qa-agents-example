using System.Diagnostics;
using System.Text.Json;

namespace Bench.Instrumentation;

/// <summary>
/// Framework-neutral timestamps, written when the test process exits, so every framework is
/// measured the same way: process start, test assembly initialised, first test started,
/// last test finished. Enabled by the BENCH_TIMING_FILE environment variable.
/// </summary>
public static class Timing
{
    public const string FileVariable = "BENCH_TIMING_FILE";

    private static long _assemblyLoaded;
    private static long _firstStart = long.MaxValue;
    private static long _lastEnd;
    private static int _tests;
    private static int _registered;

    /// <summary>Called from a module initializer in each test assembly.</summary>
    public static void AssemblyLoaded()
    {
        Interlocked.Exchange(ref _assemblyLoaded, DateTime.UtcNow.Ticks);
        if (Interlocked.Exchange(ref _registered, 1) == 0)
        {
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Write();
        }
    }

    public static void Enter()
    {
        var now = DateTime.UtcNow.Ticks;
        long seen;
        while ((seen = Volatile.Read(ref _firstStart)) > now && Interlocked.CompareExchange(ref _firstStart, now, seen) != seen)
        {
        }
    }

    public static void Exit()
    {
        var now = DateTime.UtcNow.Ticks;
        Interlocked.Increment(ref _tests);
        long seen;
        while ((seen = Volatile.Read(ref _lastEnd)) < now && Interlocked.CompareExchange(ref _lastEnd, now, seen) != seen)
        {
        }
    }

    private static void Write()
    {
        // A discovery-only process runs no test: it must not overwrite the result of the run.
        if (Environment.GetEnvironmentVariable(FileVariable) is not { Length: > 0 } file || _tests == 0)
        {
            return;
        }

        using var process = Process.GetCurrentProcess();
        var record = new Dictionary<string, long>
        {
            ["processStart"] = process.StartTime.ToUniversalTime().Ticks,
            ["assemblyLoaded"] = _assemblyLoaded,
            ["firstTestStart"] = _firstStart,
            ["lastTestEnd"] = _lastEnd,
            ["processExit"] = DateTime.UtcNow.Ticks,
            ["tests"] = _tests,
        };
        File.WriteAllText(file, JsonSerializer.Serialize(record));
    }
}
