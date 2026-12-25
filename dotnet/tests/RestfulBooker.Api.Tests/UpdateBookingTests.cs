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
        response.As<Booking>().ShouldBeEquivalentTo(replacement);
        await ShouldBeStoredAsync(created.Bookingid, replacement);
    }

    [Test]
    public async Task UpdateBooking_WithIncompleteBody_Returns400()
    {
        var created = await CreateBookingAsync();

        var response = await Api.SendRawAsync(HttpMethod.Put, $"booking/{created.Bookingid}", """{"firstname":"OnlyName"}""",
            MediaTypes.Json, MediaTypes.Json, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Body.ShouldBe("Bad Request");
        await ShouldBeStoredAsync(created.Bookingid, created.Booking);
    }

    [Test]
    public async Task UpdateBooking_WithXml_ReplacesTheBooking()
    {
        var created = await CreateBookingAsync();
        var replacement = BookingBuilder.Valid();

        var response = await Api.SendRawAsync(HttpMethod.Put, $"booking/{created.Bookingid}",
            CreateBookingTests.ToXml(replacement), MediaTypes.TextXml, MediaTypes.Xml, BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        CreateBookingTests.FromXml(System.Xml.Linq.XDocument.Parse(response.Body).Root!).ShouldBeEquivalentTo(replacement);
        await ShouldBeStoredAsync(created.Bookingid, replacement);
    }

    [Test]
    [KnownBug(Issues.MissingBookingReturns405)]
    public async Task UpdateBooking_ThatDoesNotExist_Returns405_InsteadOf404()
    {
        var response = await Api.UpdateBookingAsync(int.MaxValue, BookingBuilder.Valid(), BasicAuth);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        response.Body.ShouldBe("Method Not Allowed");
    }
}
