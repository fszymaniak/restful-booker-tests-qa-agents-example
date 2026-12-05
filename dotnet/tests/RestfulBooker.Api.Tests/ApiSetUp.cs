using System.Net;
using RestfulBooker.Api.Client;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(4)]

namespace RestfulBooker.Api.Tests;

/// <summary>Runs once for the whole assembly (it sits in the root namespace): one shared client, and a wake-up call for the Heroku dyno.</summary>
[SetUpFixture]
public sealed class ApiSetUp
{
    public static RestfulBookerClient Client { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task WakeUpApi()
    {
        Client = new RestfulBookerClient(TestSettings.ApiBaseUrl);

        // A sleeping Heroku app can need a few attempts before it answers.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var ping = await Client.PingAsync();
                if (ping.StatusCode == HttpStatusCode.Created)
                {
                    return;
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException && attempt < 5)
            {
                TestContext.Progress.WriteLine($"API not ready (attempt {attempt}): {e.Message}");
            }

            if (attempt >= 5)
            {
                Assert.Fail($"API at {TestSettings.ApiBaseUrl} is not reachable.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5 * attempt));
        }
    }

    [OneTimeTearDown]
    public void DisposeClient() => Client?.Dispose();
}
