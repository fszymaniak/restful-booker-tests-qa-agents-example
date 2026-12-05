using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class PartialUpdateBookingTests : ApiTestBase
{
    [TestCaseSource(nameof(AuthMethods))]
    [Category("Smoke")]
    public async Task PartialUpdate_WithValidAuth_ChangesOnlyGivenFields(AuthKind authKind)
    {
        var created = await CreateBookingAsync();

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid,
            new { firstname = "Patched", totalprice = 42 }, await AuthAsync(authKind));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var expected = created.Booking with { Firstname = "Patched", Totalprice = 42 };
        response.As<Booking>().ShouldBe(expected);
        (await Api.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(expected);
    }

    [Test]
    public async Task PartialUpdate_OfNestedDates_ChangesTheDates()
    {
        var created = await CreateBookingAsync();
        var newDates = new BookingDates("2040-01-01", "2040-01-05");

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid,
            new { bookingdates = new { checkin = newDates.Checkin, checkout = newDates.Checkout } }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.As<Booking>().Bookingdates.ShouldBe(newDates);
    }

    [Test]
    public async Task PartialUpdate_WithoutAuth_Returns403AndKeepsBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid, new { firstname = "Hacker" }, RequestAuth.None);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Api.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(created.Booking);
    }

    [Test]
    [KnownBug(Issues.MissingBookingReturns405)]
    public async Task PartialUpdate_ThatDoesNotExist_Returns405_InsteadOf404()
    {
        var response = await Api.PartialUpdateBookingAsync(int.MaxValue, new { firstname = "Ghost" }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }
}
