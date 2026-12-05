using NUnit.Framework.Interfaces;

namespace RestfulBooker.Ui.Tests.Infrastructure;

/// <summary>
/// Base for UI fixtures: a fresh browser context per test (from <see cref="PageTest"/>),
/// the site's base URL, and a Playwright trace kept only for failed tests.
/// </summary>
[Category("Ui")]
public abstract class UiTestBase : PageTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = TestSettings.UiBaseUrl.ToString(),
        Locale = "en-GB",
        ViewportSize = new ViewportSize { Width = 1366, Height = 900 },
    };

    [SetUp]
    public async Task StartTracing()
    {
        Context.SetDefaultTimeout(15_000);
        await Context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true, Sources = true });
    }

    [TearDown]
    public async Task KeepTraceOnFailure()
    {
        var failed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed;
        if (!failed)
        {
            await Context.Tracing.StopAsync();
            return;
        }

        var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "playwright-traces");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{Sanitize(TestContext.CurrentContext.Test.FullName)}.zip");
        await Context.Tracing.StopAsync(new TracingStopOptions { Path = path });
        TestContext.AddTestAttachment(path, "Playwright trace: open with 'pwsh playwright.ps1 show-trace <file>' or trace.playwright.dev");
    }

    private static string Sanitize(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c is '"' or ' ' ? '_' : c));
}
