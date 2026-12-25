using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class DeleteBookingTests : ApiTestBase
{
    [TestCaseSource(nameof(AuthMethods))]
    [Category("Smoke")]
    [Description("Documented: DELETE answers 201 Created.")]
    public async Task DeleteBooking_WithValidAuth_Returns201AndRemovesBooking(AuthKind authKind)
    {
        var created = await CreateBookingAsync();

        var response = await Api.DeleteBookingAsync(created.Bookingid, await AuthAsync(authKind));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Body.ShouldBe("Created");
        (await Api.GetBookingAsync(created.Bookingid)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    [KnownBug(Issues.MissingBookingReturns405)]
    public async Task DeleteBooking_Twice_SecondReturns405_InsteadOf404()
    {
        var created = await CreateBookingAsync();
        (await Api.DeleteBookingAsync(created.Bookingid, BasicAuth)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var second = await Api.DeleteBookingAsync(created.Bookingid, BasicAuth);

        second.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
        second.Body.ShouldBe("Method Not Allowed");
    }
}
