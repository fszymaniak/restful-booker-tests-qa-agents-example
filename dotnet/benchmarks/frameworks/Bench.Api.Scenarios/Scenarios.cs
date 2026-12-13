using System.Globalization;
using System.Net;
using RestfulBooker.Api.Client;
using Shouldly;

namespace Bench.Api.Scenarios;

/// <summary>
/// Test bodies of the "Api" workload: a representative sample of the API suite, written once and
/// called from every framework, so only the framework around them differs. Each scenario deletes
/// what it creates, so the in-memory store of restful-booker does not grow between runs.
/// </summary>
internal static class Api
{
    private static readonly Lazy<RestfulBookerClient> Shared = new(() =>
        new RestfulBookerClient(new Uri(Environment.GetEnvironmentVariable("RESTFUL_BOOKER_API_URL") ?? "http://localhost:3001")));

    public static RestfulBookerClient Client => Shared.Value;

    public static RequestAuth Basic { get; } = RequestAuth.Basic("admin", "password123");

    public static Credentials Admin { get; } = new("admin", "password123");

    public static string Tag() => "Bn" + Guid.NewGuid().ToString("N")[..8];

    public static Booking NewBooking(string? firstname = null, string? lastname = null)
    {
        var checkIn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(Random.Shared.Next(400, 3000));
        return new Booking(firstname ?? "Ann", lastname ?? Tag(), 150, true,
            new BookingDates(Date(checkIn), Date(checkIn.AddDays(3))), "Breakfast");
    }

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static async Task<CreatedBooking> CreateAsync(Booking? booking = null) =>
        await Client.CreateBookingOrThrowAsync(booking ?? NewBooking());

    public static async Task DeleteAsync(int id) => await Client.DeleteBookingAsync(id, Basic);

    public static async Task<int[]> IdsAsync(BookingFilter filter)
    {
        var response = await Client.GetBookingIdsAsync(filter);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return [.. response.As<BookingId[]>().Select(b => b.Bookingid)];
    }
}

public static class AuthScenarios
{
    public static async Task Ping_Returns201() =>
        (await Api.Client.PingAsync()).StatusCode.ShouldBe(HttpStatusCode.Created);

    public static async Task CreateToken_WithValidCredentials_ReturnsToken() =>
        (await Api.Client.CreateTokenAsync(Api.Admin)).As<AuthResponse>().Token.ShouldNotBeNullOrWhiteSpace();

    public static async Task CreateToken_WithWrongPassword_Returns200WithReason()
    {
        var response = await Api.Client.CreateTokenAsync(Api.Admin with { Password = "wrong" });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.As<AuthResponse>().Reason.ShouldBe("Bad credentials");
    }

    public static async Task CreateToken_TwiceInARow_ReturnsDifferentTokens()
    {
        var first = await Api.Client.GetTokenAsync(Api.Admin);
        var second = await Api.Client.GetTokenAsync(Api.Admin);
        first.ShouldNotBe(second);
    }
}

public static class CreateScenarios
{
    public static async Task CreateBooking_EchoesTheBooking()
    {
        var booking = Api.NewBooking();
        var created = await Api.CreateAsync(booking);
        try
        {
            created.Booking.ShouldBe(booking);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task CreateBooking_ThenGet_ReturnsTheSameBooking()
    {
        var created = await Api.CreateAsync();
        try
        {
            (await Api.Client.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(created.Booking);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task GetBooking_Unknown_Returns404() =>
        (await Api.Client.GetBookingAsync(999_999_999)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

    public static async Task GetBookingIds_WithoutFilter_ContainsANewBooking()
    {
        var created = await Api.CreateAsync();
        try
        {
            (await Api.Client.GetBookingIdsAsync()).As<BookingId[]>().ShouldContain(new BookingId(created.Bookingid));
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }
}

public static class UpdateScenarios
{
    public static async Task UpdateBooking_WithToken_ReplacesTheBooking()
    {
        var created = await Api.CreateAsync();
        try
        {
            var token = await Api.Client.GetTokenAsync(Api.Admin);
            var replacement = created.Booking with { Firstname = "Bob", Totalprice = 999 };
            (await Api.Client.UpdateBookingAsync(created.Bookingid, replacement, RequestAuth.Token(token))).As<Booking>().ShouldBe(replacement);
            (await Api.Client.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(replacement);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task PartialUpdate_WithBasicAuth_ChangesOnlyTheFirstname()
    {
        var created = await Api.CreateAsync();
        try
        {
            (await Api.Client.PartialUpdateBookingAsync(created.Bookingid, new { firstname = "Cid" }, Api.Basic))
                .As<Booking>().ShouldBe(created.Booking with { Firstname = "Cid" });
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task UpdateBooking_WithoutAuth_Returns403AndLeavesItUnchanged()
    {
        var created = await Api.CreateAsync();
        try
        {
            (await Api.Client.UpdateBookingAsync(created.Bookingid, created.Booking with { Firstname = "Eve" }, RequestAuth.None))
                .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await Api.Client.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(created.Booking);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task DeleteBooking_WithBasicAuth_Returns201AndRemovesIt()
    {
        var created = await Api.CreateAsync();
        (await Api.Client.DeleteBookingAsync(created.Bookingid, Api.Basic)).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await Api.Client.GetBookingAsync(created.Bookingid)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}

public static class FilterScenarios
{
    public static async Task GetBookingIds_ByFirstAndLastName_ReturnsOnlyThatBooking()
    {
        var created = await Api.CreateAsync();
        try
        {
            (await Api.IdsAsync(new BookingFilter(created.Booking.Firstname, created.Booking.Lastname))).ShouldBe([created.Bookingid]);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task GetBookingIds_ByLastnameSharedByThree_ReturnsAllThree()
    {
        var lastname = Api.Tag();
        var ids = new List<int>();
        try
        {
            foreach (var firstname in new[] { "Ann", "Bob", "Cid" })
            {
                ids.Add((await Api.CreateAsync(Api.NewBooking(firstname, lastname))).Bookingid);
            }

            (await Api.IdsAsync(new BookingFilter(Lastname: lastname))).ShouldBe(ids, ignoreOrder: true);
        }
        finally
        {
            foreach (var id in ids)
            {
                await Api.DeleteAsync(id);
            }
        }
    }

    public static async Task GetBookingIds_ByCheckinTheDayBefore_IncludesTheBooking()
    {
        var created = await Api.CreateAsync();
        try
        {
            var dayBefore = Api.Date(DateOnly.ParseExact(created.Booking.Bookingdates.Checkin, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(-1));
            (await Api.IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: dayBefore))).ShouldContain(created.Bookingid);
        }
        finally
        {
            await Api.DeleteAsync(created.Bookingid);
        }
    }

    public static async Task GetBookingIds_ByUnknownName_ReturnsEmptyList() =>
        (await Api.IdsAsync(new BookingFilter(Lastname: "NoSuchGuest" + Api.Tag()))).ShouldBeEmpty();
}
