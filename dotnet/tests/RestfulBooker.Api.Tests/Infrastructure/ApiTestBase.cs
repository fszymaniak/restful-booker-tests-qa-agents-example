using RestfulBooker.Api.Tests;
using System.Collections.Concurrent;
using RestfulBooker.Api.Client;

namespace RestfulBooker.Api.Tests.Infrastructure;

/// <summary>
/// Base for API fixtures: gives the shared client, admin credentials and a way to create
/// bookings that are removed again after the test (best effort, the demo resets anyway).
/// </summary>
public abstract class ApiTestBase
{
    private readonly ConcurrentBag<int> _createdIds = [];

    protected static RestfulBookerClient Api => ApiSetUp.Client;

    protected static Credentials Admin { get; } = new(TestSettings.ApiUsername, TestSettings.ApiPassword);

    protected static RequestAuth BasicAuth { get; } = RequestAuth.Basic(TestSettings.ApiUsername, TestSettings.ApiPassword);

    /// <summary>The two ways the API accepts for write operations; used as a test case source.</summary>
    protected static IEnumerable<TestCaseData> AuthMethods()
    {
        yield return new TestCaseData(AuthKind.TokenCookie).SetArgDisplayNames("token cookie");
        yield return new TestCaseData(AuthKind.BasicAuth).SetArgDisplayNames("basic auth");
    }

    protected static async Task<RequestAuth> AuthAsync(AuthKind kind) => kind switch
    {
        AuthKind.TokenCookie => RequestAuth.Token(await Api.GetTokenAsync(Admin)),
        AuthKind.BasicAuth => BasicAuth,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    protected async Task<CreatedBooking> CreateBookingAsync(Booking? booking = null)
    {
        var created = await Api.CreateBookingOrThrowAsync(booking ?? BookingBuilder.Valid());
        Track(created.Bookingid);
        return created;
    }

    /// <summary>Asserts the stored booking still equals <paramref name="expected"/>, e.g. after a rejected write.</summary>
    protected static async Task ShouldBeStoredAsync(int bookingId, Booking expected)
    {
        var response = await Api.GetBookingAsync(bookingId);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, response.ToString());
        response.As<Booking>().ShouldBeEquivalentTo(expected);
    }

    /// <summary>Ids of bookings with this last name; tests give every booking a unique one.</summary>
    protected static async Task<int[]> IdsByLastnameAsync(string lastname)
    {
        var response = await Api.GetBookingIdsAsync(new BookingFilter(Lastname: lastname));
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, response.ToString());
        return [.. response.As<BookingId[]>().Select(b => b.Bookingid)];
    }

    /// <summary>Registers a booking created outside <see cref="CreateBookingAsync"/> for clean-up.</summary>
    protected void Track(int bookingId) => _createdIds.Add(bookingId);

    [TearDown]
    public async Task DeleteCreatedBookings()
    {
        while (_createdIds.TryTake(out var id))
        {
            try
            {
                await Api.DeleteBookingAsync(id, BasicAuth);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                // Clean-up must never fail a test (a slow dyno can time out).
                TestContext.Progress.WriteLine($"Could not delete booking {id}: {e.Message}");
            }
        }
    }
}

public enum AuthKind
{
    TokenCookie,
    BasicAuth,
}
