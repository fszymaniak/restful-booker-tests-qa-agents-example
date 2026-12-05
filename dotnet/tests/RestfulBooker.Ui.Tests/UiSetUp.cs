[assembly: Parallelizable(ParallelScope.Fixtures)]

namespace RestfulBooker.Ui.Tests;

[SetUpFixture]
public sealed class UiSetUp
{
    [OneTimeSetUp]
    public void ExpectationTimeout() =>
        // The demo is shared and sometimes slow; give web-first assertions some slack.
        Assertions.SetDefaultExpectTimeout(10_000);
}
