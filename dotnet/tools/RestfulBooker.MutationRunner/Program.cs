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
//       [--mutant <id>]... [--generated] [--configuration Release] [--output mutation-results] [--fail-on-survivors]
//
// --generated replaces the hand-written catalog: the baseline run records every response (API: the
// HttpClient's, UI: the browser's /ui-api calls), and the mutants are derived from that recording
// (see GeneratedMutants). Without --suite it covers the API suite only, as before, unless the
// --mutant ids name generated UI mutants.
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
var recording = Path.Combine(options.Output, "recording.jsonl");
var results = new List<MutantResult>();

foreach (var suite in suites)
{
    Console.WriteLine($"== {suite}: baseline run without mutant");
    File.Delete(recording);
    var baseline = await RunAsync(projects[suite], $"baseline-{suite}", mutantId: null, options, options.Generated ? recording : null);
    if (baseline.Failed.Count > 0 || baseline.ExitCode != 0)
    {
        Console.Error.WriteLine($"Baseline of '{suite}' is not green ({baseline.Failed.Count} failed, exit {baseline.ExitCode}). Fix that first; mutation results would mean nothing.");
        await File.WriteAllTextAsync(Path.Combine(options.Output, "report.md"), $"# Mutation testing\n\nBaseline of `{suite}` failed; no mutants were run.\n");
        return 2;
    }

    var catalog = options.Generated
        ? GeneratedMutants.FromRecording(File.ReadLines(recording).Select(l => JsonSerializer.Deserialize<RecordedResponse>(l)!))
        : Mutants.All;
    var mutants = catalog.Where(m => m.Suite == suite && (options.Mutants.Count == 0 || options.Mutants.Contains(m.Id))).ToList();
    Console.WriteLine($"   {mutants.Count} mutants");
    foreach (var (mutant, index) in mutants.Select((m, i) => (m, i + 1)))
    {
        Console.WriteLine($"== {suite} [{index}/{mutants.Count}]: {mutant.Id}");
        var run = await RunAsync(projects[suite], FileName(mutant.Id), mutant.Id, options, recordTo: null);
        var status = run.Failed.Count > 0 ? "killed" : run.ExitCode == 0 ? "survived" : "error";
        var category = GeneratedMutants.IsGenerated(mutant.Id) ? GeneratedMutants.Category(mutant.Id) : "hand-written";
        results.Add(new MutantResult(mutant.Id, suite, category, mutant.Description, status, run.Failed, run.Duration));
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

// Generated ids hold spaces and braces: keep file names portable and unique.
static string FileName(string id)
{
    if (!GeneratedMutants.IsGenerated(id))
    {
        return id;
    }

    var hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(id)))[..8];
    var slug = System.Text.RegularExpressions.Regex.Replace(id, "[^A-Za-z0-9.+-]+", "_", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
    return $"{slug[..Math.Min(slug.Length, 80)]}-{hash}";
}

static async Task<RunOutcome> RunAsync(string project, string name, string? mutantId, Options options, string? recordTo)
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
    start.Environment.Remove(GeneratedMutants.RecordVariable);
    if (recordTo is not null)
    {
        start.Environment[GeneratedMutants.RecordVariable] = recordTo;
    }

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

internal sealed record MutantResult(string Id, string Suite, string Category, string Description, string Status, List<string> KilledBy, TimeSpan Duration);

internal sealed record Options(string Suite, IReadOnlySet<string> Mutants, bool Generated, string Configuration, string Output, bool FailOnSurvivors)
{
    public static Options Parse(string[] args)
    {
        string? suite = null;
        string configuration = "Release", output = "mutation-results";
        var mutants = new HashSet<string>(StringComparer.Ordinal);
        var failOnSurvivors = false;
        var generated = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--suite": suite = args[++i]; break;
                case "--mutant": mutants.Add(args[++i]); break;
                case "--configuration": configuration = args[++i]; break;
                case "--output": output = args[++i]; break;
                case "--fail-on-survivors": failOnSurvivors = true; break;
                case "--generated": generated = true; break;
                default: throw new ArgumentException($"Unknown argument '{args[i]}'.");
            }
        }

        // Without --suite, --generated measures the API suite, or the suites of the generated ids given with --mutant.
        var idSuites = mutants.Where(GeneratedMutants.IsGenerated).Select(id => GeneratedMutants.Parse(id).Suite).Distinct().ToList();
        suite ??= !generated ? "all" : idSuites.Count == 1 ? idSuites[0] : idSuites.Count > 1 ? "all" : "api";
        if (suite is not ("api" or "ui" or "all"))
        {
            throw new ArgumentException("--suite must be api, ui or all.");
        }

        var unknown = mutants.Where(id => !GeneratedMutants.IsGenerated(id) && RestfulBooker.Tests.Common.Mutation.Mutants.All.All(m => m.Id != id)).ToList();
        if (unknown.Count > 0)
        {
            throw new ArgumentException($"Unknown mutant(s): {string.Join(", ", unknown)}");
        }

        return new Options(suite, mutants, generated, configuration, Path.GetFullPath(output), failOnSurvivors);
    }
}

internal static class Report
{
    public static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Markdown(IReadOnlyList<MutantResult> results)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Mutation testing of the integration suites").AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"**Score: {Score(results)}.** A surviving mutant is a defect no test would notice.");
        sb.AppendLine();

        var categories = results.GroupBy(r => r.Category).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        if (categories.Count > 1 || categories.Any(c => c.Key != "hand-written"))
        {
            sb.AppendLine("| Category | Killed | What it means |").AppendLine("|---|---|---|");
            foreach (var group in categories)
            {
                var meaning = group.Key switch
                {
                    "value" => "Response stays schema-valid, only a value is wrong. **The honest score.**",
                    "shape" => "Contract broken (field dropped, wrong media type). The strict JSON options kill these for free.",
                    "status" => "Neighbouring status code.",
                    _ => "Hand-written mutants.",
                };
                sb.AppendLine(CultureInfo.InvariantCulture, $"| {group.Key} | {Score([.. group])} | {meaning} |");
            }

            sb.AppendLine();
        }

        var open = results.Where(r => r.Status != "killed").OrderBy(r => r.Status, StringComparer.Ordinal).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
        if (open.Count > 0)
        {
            sb.AppendLine("## Survivors and errors").AppendLine();
            sb.AppendLine("| Result | Category | Mutant |").AppendLine("|---|---|---|");
            foreach (var r in open)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"| {(r.Status == "survived" ? "❌ survived" : "⚠️ error")} | {r.Category} | `{r.Id}` |");
            }

            sb.AppendLine();
        }

        sb.AppendLine("<details><summary>Killed mutants</summary>").AppendLine();
        sb.AppendLine("| Category | Mutant | Simulated defect | Killed by |").AppendLine("|---|---|---|---|");
        foreach (var r in results.Where(r => r.Status == "killed").OrderBy(r => r.Id, StringComparer.Ordinal))
        {
            var by = string.Join("<br>", r.KilledBy.Take(3).Select(t => $"`{t}`")) + (r.KilledBy.Count > 3 ? $"<br>+{r.KilledBy.Count - 3} more" : string.Empty);
            sb.AppendLine(CultureInfo.InvariantCulture, $"| {r.Category} | `{r.Id}` | {r.Description} | {by} |");
        }

        sb.AppendLine().AppendLine("</details>");
        return sb.ToString();
    }

    private static string Score(IReadOnlyList<MutantResult> results)
    {
        var killed = results.Count(r => r.Status == "killed");
        var percent = results.Count == 0 ? 0 : 100.0 * killed / results.Count;
        return string.Create(CultureInfo.InvariantCulture, $"{killed}/{results.Count} killed ({percent:F0}%)");
    }
}
