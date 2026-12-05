using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using RestfulBooker.Tests.Common.Mutation;

// Mutation testing of the integration suites (see issue #13, option B).
// For every mutant: run the suite with RB_MUTANT set, read the TRX, and record
// whether at least one test failed (killed) or none did (survived).
//
//   dotnet run --project tools/RestfulBooker.MutationRunner -- [--suite api|ui|all]
//       [--mutant <id>]... [--configuration Release] [--output mutation-results] [--fail-on-survivors]
//
// Run from the dotnet/ folder, after building the test projects with the same configuration.

var options = Options.Parse(args);
Directory.CreateDirectory(options.Output);

var projects = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["api"] = "tests/RestfulBooker.Api.Tests",
    ["ui"] = "tests/RestfulBooker.Ui.Tests",
};
var suites = options.Suite == "all" ? ["api", "ui"] : new[] { options.Suite };
var results = new List<MutantResult>();

foreach (var suite in suites)
{
    Console.WriteLine($"== {suite}: baseline run without mutant");
    var baseline = await RunAsync(projects[suite], $"baseline-{suite}", mutantId: null, options);
    if (baseline.Failed.Count > 0 || baseline.ExitCode != 0)
    {
        Console.Error.WriteLine($"Baseline of '{suite}' is not green ({baseline.Failed.Count} failed, exit {baseline.ExitCode}). Fix that first; mutation results would mean nothing.");
        await File.WriteAllTextAsync(Path.Combine(options.Output, "report.md"), $"# Mutation testing\n\nBaseline of `{suite}` failed; no mutants were run.\n");
        return 2;
    }

    var mutants = Mutants.All.Where(m => m.Suite == suite && (options.Mutants.Count == 0 || options.Mutants.Contains(m.Id))).ToList();
    foreach (var mutant in mutants)
    {
        Console.WriteLine($"== {suite}: {mutant.Id}");
        var run = await RunAsync(projects[suite], mutant.Id, mutant.Id, options);
        var status = run.Failed.Count > 0 ? "killed" : run.ExitCode == 0 ? "survived" : "error";
        results.Add(new MutantResult(mutant.Id, suite, mutant.Description, status, run.Failed, run.Duration));
        Console.WriteLine($"   {status.ToUpperInvariant()} ({run.Failed.Count} failing tests, {run.Duration.TotalSeconds:F0}s)");
    }
}

var report = Report.Markdown(results);
await File.WriteAllTextAsync(Path.Combine(options.Output, "report.md"), report);
await File.WriteAllTextAsync(Path.Combine(options.Output, "report.json"),
    JsonSerializer.Serialize(results, Report.JsonOptions));
if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
{
    await File.AppendAllTextAsync(summary, report);
}

Console.WriteLine();
Console.WriteLine(report);
return options.FailOnSurvivors && results.Any(r => r.Status != "killed") ? 1 : 0;

static async Task<RunOutcome> RunAsync(string project, string name, string? mutantId, Options options)
{
    var trx = $"{name}.trx";
    var start = new ProcessStartInfo("dotnet")
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    foreach (var arg in new[]
             {
                 "test", project, "-c", options.Configuration, "--no-build",
                 "--logger", $"trx;LogFileName={trx}", "--results-directory", options.Output,
             })
    {
        start.ArgumentList.Add(arg);
    }

    start.Environment.Remove(Mutants.EnvironmentVariable);
    if (mutantId is not null)
    {
        start.Environment[Mutants.EnvironmentVariable] = mutantId;
    }

    var watch = Stopwatch.StartNew();
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start dotnet test.");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
    try
    {
        await process.WaitForExitAsync(timeout.Token);
    }
    catch (OperationCanceledException)
    {
        process.Kill(entireProcessTree: true);
    }

    await File.WriteAllTextAsync(Path.Combine(options.Output, $"{name}.log"), await stdout + await stderr);
    var trxPath = Path.Combine(options.Output, trx);
    return new RunOutcome(process.HasExited ? process.ExitCode : -1, FailedTests(trxPath), watch.Elapsed);
}

static List<string> FailedTests(string trxPath)
{
    if (!File.Exists(trxPath))
    {
        return [];
    }

    XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
    return [.. XDocument.Load(trxPath).Descendants(ns + "UnitTestResult")
        .Where(r => (string?)r.Attribute("outcome") == "Failed")
        .Select(r => (string)r.Attribute("testName")!)
        .Order(StringComparer.Ordinal)];
}

internal sealed record RunOutcome(int ExitCode, List<string> Failed, TimeSpan Duration);

internal sealed record MutantResult(string Id, string Suite, string Description, string Status, List<string> KilledBy, TimeSpan Duration);

internal sealed record Options(string Suite, IReadOnlySet<string> Mutants, string Configuration, string Output, bool FailOnSurvivors)
{
    public static Options Parse(string[] args)
    {
        string suite = "all", configuration = "Release", output = "mutation-results";
        var mutants = new HashSet<string>(StringComparer.Ordinal);
        var failOnSurvivors = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--suite": suite = args[++i]; break;
                case "--mutant": mutants.Add(args[++i]); break;
                case "--configuration": configuration = args[++i]; break;
                case "--output": output = args[++i]; break;
                case "--fail-on-survivors": failOnSurvivors = true; break;
                default: throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        if (suite is not ("api" or "ui" or "all"))
        {
            throw new ArgumentException("--suite must be api, ui or all.");
        }

        var unknown = mutants.Where(id => RestfulBooker.Tests.Common.Mutation.Mutants.All.All(m => m.Id != id)).ToList();
        if (unknown.Count > 0)
        {
            throw new ArgumentException($"Unknown mutant(s): {string.Join(", ", unknown)}");
        }

        return new Options(suite, mutants, configuration, Path.GetFullPath(output), failOnSurvivors);
    }
}

internal static class Report
{
    public static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Markdown(IReadOnlyList<MutantResult> results)
    {
        var killed = results.Count(r => r.Status == "killed");
        var sb = new StringBuilder();
        sb.AppendLine("# Mutation testing of the integration suites").AppendLine();
        var percent = results.Count == 0 ? 0 : 100.0 * killed / results.Count;
        sb.AppendLine(CultureInfo.InvariantCulture, $"**Score: {killed}/{results.Count} mutants killed ({percent:F0}%).** A surviving mutant is a defect no test would notice.");
        sb.AppendLine();
        sb.AppendLine("| Result | Mutant | Simulated defect | Killed by |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var r in results.OrderBy(r => r.Status switch { "survived" => 0, "error" => 1, _ => 2 }).ThenBy(r => r.Id, StringComparer.Ordinal))
        {
            var icon = r.Status switch { "killed" => "✅ killed", "survived" => "❌ survived", _ => "⚠️ error" };
            var by = r.KilledBy.Count == 0
                ? "—"
                : string.Join("<br>", r.KilledBy.Take(3).Select(t => $"`{t}`")) + (r.KilledBy.Count > 3 ? $"<br>+{r.KilledBy.Count - 3} more" : string.Empty);
            sb.AppendLine(CultureInfo.InvariantCulture, $"| {icon} | `{r.Id}` | {r.Description} | {by} |");
        }

        return sb.ToString();
    }
}
