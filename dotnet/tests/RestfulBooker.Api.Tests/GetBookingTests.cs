using System.Net;
using System.Xml.Linq;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class GetBookingTests : ApiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task GetBooking_AsJson_ReturnsTheStoredBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.GetBookingAsync(created.Bookingid);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.MediaType.ShouldBe(MediaTypes.Json);
        response.As<Booking>().ShouldBe(created.Booking);
    }

    [Test]
    public async Task GetBooking_AsXml_ReturnsTheStoredBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.GetBookingAsync(created.Bookingid, MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var xml = XDocument.Parse(response.Body).Root!;
        xml.Name.LocalName.ShouldBe("booking");
        xml.Element("firstname")!.Value.ShouldBe(created.Booking.Firstname);
        xml.Element("lastname")!.Value.ShouldBe(created.Booking.Lastname);
        xml.Element("totalprice")!.Value.ShouldBe(created.Booking.Totalprice!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        xml.Element("bookingdates")!.Element("checkin")!.Value.ShouldBe(created.Booking.Bookingdates.Checkin);
    }

    [Test]
    public async Task GetBooking_ThatDoesNotExist_Returns404()
    {
        var response = await Api.GetBookingAsync(int.MaxValue);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [TestCase("abc")]
    [TestCase("-1")]
    public async Task GetBooking_WithInvalidId_Returns404(string id)
    {
        var response = await Api.GetBookingAsync(id);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
