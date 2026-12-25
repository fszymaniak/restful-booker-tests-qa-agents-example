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
        response.As<Booking>().ShouldBeEquivalentTo(expected);
        await ShouldBeStoredAsync(created.Bookingid, expected);
    }

    [Test]
    public async Task PartialUpdate_OfNestedDates_ChangesTheDates()
    {
        var created = await CreateBookingAsync();
        var newDates = new BookingDates("2040-01-01", "2040-01-05");

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid,
            new { bookingdates = new { checkin = newDates.Checkin, checkout = newDates.Checkout } }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var expected = created.Booking with { Bookingdates = newDates };
        response.As<Booking>().ShouldBeEquivalentTo(expected);
        await ShouldBeStoredAsync(created.Bookingid, expected);
    }

    [Test]
    public async Task PartialUpdate_OfEveryOtherField_ChangesThemAndKeepsTheRest()
    {
        var created = await CreateBookingAsync();

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid,
            new { lastname = created.Booking.Lastname + "x", depositpaid = !created.Booking.Depositpaid, additionalneeds = "Late checkout" }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var expected = created.Booking with
        {
            Lastname = created.Booking.Lastname + "x",
            Depositpaid = !created.Booking.Depositpaid,
            Additionalneeds = "Late checkout",
        };
        await ShouldBeStoredAsync(created.Bookingid, expected);
    }

    [Test]
    public async Task PartialUpdate_WithEmptyBody_KeepsTheBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.PartialUpdateBookingAsync(created.Bookingid, new { }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        await ShouldBeStoredAsync(created.Bookingid, created.Booking);
    }

    [Test]
    [KnownBug(Issues.MissingBookingReturns405)]
    public async Task PartialUpdate_ThatDoesNotExist_Returns405_InsteadOf404()
    {
        var response = await Api.PartialUpdateBookingAsync(int.MaxValue, new { firstname = "Ghost" }, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        response.Body.ShouldBe("Method Not Allowed");
    }
}
