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
        response.As<Booking>().ShouldBeEquivalentTo(created.Booking);
    }

    [Test]
    public async Task GetBooking_AsXml_ReturnsEveryField()
    {
        var created = await CreateBookingAsync();

        var response = await Api.GetBookingAsync(created.Bookingid, MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var root = XDocument.Parse(response.Body).Root!;
        root.Name.LocalName.ShouldBe("booking");
        CreateBookingTests.FromXml(root).ShouldBeEquivalentTo(created.Booking);
    }

    [Test]
    [KnownBug(Issues.XmlServedAsTextHtml)]
    public async Task GetBooking_AsXml_IsLabelledTextHtml_InsteadOfXml()
    {
        var created = await CreateBookingAsync();

        var response = await Api.GetBookingAsync(created.Bookingid, MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Body.ShouldStartWith("<?xml");
        response.MediaType.ShouldBe("text/html");
    }

    [Test]
    public async Task GetBooking_ThatDoesNotExist_Returns404()
    {
        var response = await Api.GetBookingAsync(int.MaxValue);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Body.ShouldBe("Not Found");
    }

    [TestCase("abc")]
    [TestCase("-1")]
    public async Task GetBooking_WithInvalidId_Returns404(string id)
    {
        var response = await Api.GetBookingAsync(id);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Body.ShouldBe("Not Found");
    }
}
