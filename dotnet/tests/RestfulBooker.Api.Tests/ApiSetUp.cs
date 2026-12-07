using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Tests.Common.Mutation;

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
        var mutant = Mutants.ActiveFor("api");
        if (mutant is not null)
        {
            TestContext.Progress.WriteLine($"MUTANT ACTIVE: {mutant}");
        }

        DelegatingHandler? interceptor = mutant is not null ? new MutationHandler(mutant)
            : GeneratedMutants.RecordingFile is { } recording ? new RecordingHandler(recording)
            : null;
        Client = new RestfulBookerClient(TestSettings.ApiBaseUrl, interceptor);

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

                if ((int)ping.StatusCode < 500 && ping.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    Assert.Fail($"GET /ping answered {(int)ping.StatusCode} instead of 201.");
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
