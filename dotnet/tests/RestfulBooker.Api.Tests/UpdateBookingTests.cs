using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class UpdateBookingTests : ApiTestBase
{
    [TestCaseSource(nameof(AuthMethods))]
    [Category("Smoke")]
    public async Task UpdateBooking_WithValidAuth_ReplacesTheBooking(AuthKind authKind)
    {
        var created = await CreateBookingAsync();
        var replacement = BookingBuilder.Valid();

        var response = await Api.UpdateBookingAsync(created.Bookingid, replacement, await AuthAsync(authKind));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.As<Booking>().ShouldBe(replacement);
        (await Api.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(replacement);
    }

    [Test]
    public async Task UpdateBooking_WithoutAuth_Returns403AndKeepsBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.UpdateBookingAsync(created.Bookingid, BookingBuilder.Valid(), RequestAuth.None);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Api.GetBookingAsync(created.Bookingid)).As<Booking>().ShouldBe(created.Booking);
    }

    [Test]
    public async Task UpdateBooking_WithInvalidToken_Returns403()
    {
        var created = await CreateBookingAsync();

        var response = await Api.UpdateBookingAsync(created.Bookingid, BookingBuilder.Valid(), RequestAuth.Token("invalid-token"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task UpdateBooking_WithWrongBasicPassword_Returns403()
    {
        var created = await CreateBookingAsync();

        var response = await Api.UpdateBookingAsync(created.Bookingid, BookingBuilder.Valid(), RequestAuth.Basic("admin", "wrong"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task UpdateBooking_WithIncompleteBody_Returns400()
    {
        var created = await CreateBookingAsync();

        var response = await Api.SendRawAsync(HttpMethod.Put, $"booking/{created.Bookingid}", """{"firstname":"OnlyName"}""",
            MediaTypes.Json, MediaTypes.Json, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    [KnownBug(Issues.MissingBookingReturns405)]
    public async Task UpdateBooking_ThatDoesNotExist_Returns405_InsteadOf404()
    {
        var response = await Api.UpdateBookingAsync(int.MaxValue, BookingBuilder.Valid(), BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }
}
