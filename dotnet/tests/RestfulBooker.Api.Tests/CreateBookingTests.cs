using System.Globalization;
using System.Net;
using System.Xml.Linq;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class CreateBookingTests : ApiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task CreateBooking_WithValidJson_ReturnsIdAndEchoesBooking()
    {
        var booking = BookingBuilder.Valid();

        var response = await Api.CreateBookingAsync(booking);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        created.Bookingid.ShouldBeGreaterThan(0);
        created.Booking.ShouldBe(booking);
    }

    [Test]
    public async Task CreateBooking_ThenGet_ReturnsTheSameBooking()
    {
        var created = await CreateBookingAsync();

        var stored = (await Api.GetBookingAsync(created.Bookingid)).As<Booking>();

        stored.ShouldBe(created.Booking);
    }

    [Test]
    public async Task CreateBooking_WithoutAdditionalNeeds_IsAccepted()
    {
        var booking = BookingBuilder.Valid() with { Additionalneeds = null };

        var created = await CreateBookingAsync(booking);

        created.Booking.Additionalneeds.ShouldBeNull();
    }

    [Test]
    public async Task CreateBooking_WithXml_ReturnsCreatedBookingXml()
    {
        var booking = BookingBuilder.Valid();

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToXml(booking), MediaTypes.TextXml, MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        var root = XDocument.Parse(response.Body).Root!;
        root.Name.LocalName.ShouldBe("created-booking");
        Track(int.Parse(root.Element("bookingid")!.Value, CultureInfo.InvariantCulture));
        root.Element("booking")!.Element("lastname")!.Value.ShouldBe(booking.Lastname);
    }

    [Test]
    [KnownBug(Issues.XmlWithCharsetReturns500)]
    [Description("The same XML body that works with 'text/xml' fails once the standard charset parameter is added.")]
    public async Task CreateBooking_WithXmlAndCharsetParameter_Returns500_InsteadOfCreating()
    {
        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToXml(BookingBuilder.Valid()),
            MediaTypes.TextXml + "; charset=utf-8", MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Test]
    public async Task CreateBooking_WithMalformedJson_Returns400()
    {
        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", "{not json", MediaTypes.Json, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    [KnownBug(Issues.FormUrlEncodedCreateIsBroken)]
    [Description("Docs list application/x-www-form-urlencoded as supported. The server answers 200 with a JavaScript error text and creates nothing.")]
    public async Task CreateBooking_WithFormUrlEncoded_Returns200WithServerError_InsteadOfCreating()
    {
        var booking = BookingBuilder.Valid();
        var form = $"firstname={booking.Firstname}&lastname={booking.Lastname}&totalprice={booking.Totalprice}&depositpaid=true"
                 + $"&bookingdates%5Bcheckin%5D={booking.Bookingdates.Checkin}&bookingdates%5Bcheckout%5D={booking.Bookingdates.Checkout}";

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", form, MediaTypes.FormUrlEncoded, MediaTypes.FormUrlEncoded);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Body.ShouldContain("formurlencoded is not a function");
    }

    [TestCase("""{"firstname":"Jim"}""", TestName = "CreateBooking_WithOnlyFirstname_Returns500_InsteadOf400")]
    [TestCase("{}", TestName = "CreateBooking_WithEmptyObject_Returns500_InsteadOf400")]
    [TestCase("""{"firstname":"Jim","lastname":"Brown","totalprice":1,"depositpaid":true}""", TestName = "CreateBooking_WithoutBookingDates_Returns500_InsteadOf400")]
    [KnownBug(Issues.MissingFieldsReturn500)]
    public async Task CreateBooking_WithMissingRequiredFields(string body)
    {
        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", body, MediaTypes.Json, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    [Test]
    [KnownBug(Issues.DecimalPriceIsTruncated)]
    [Description("totalprice is documented as a Number; 10.75 is stored as 10.")]
    public async Task CreateBooking_WithDecimalPrice_TruncatesIt_InsteadOfStoringIt()
    {
        var created = await CreateBookingAsync(BookingBuilder.Valid() with { Totalprice = 10.75m });

        created.Booking.Totalprice.ShouldBe(10m);
    }

    [Test]
    [KnownBug(Issues.NonNumericPriceStoredAsNull)]
    public async Task CreateBooking_WithNonNumericPrice_StoresNull_InsteadOfRejecting()
    {
        var booking = BookingBuilder.Valid();
        var body = $$$"""
            {"firstname":"{{{booking.Firstname}}}","lastname":"{{{booking.Lastname}}}","totalprice":"abc","depositpaid":true,
             "bookingdates":{"checkin":"{{{booking.Bookingdates.Checkin}}}","checkout":"{{{booking.Bookingdates.Checkout}}}"}}
            """;

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", body, MediaTypes.Json, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        created.Booking.Totalprice.ShouldBeNull();
    }

    [Test]
    [KnownBug(Issues.InvalidDateStoredAsNaN)]
    public async Task CreateBooking_WithInvalidDate_StoresNaNDate_InsteadOfRejecting()
    {
        var booking = BookingBuilder.Valid();
        var created = await CreateBookingAsync(booking with { Bookingdates = booking.Bookingdates with { Checkin = "not-a-date" } });

        created.Booking.Bookingdates.Checkin.ShouldBe("0NaN-aN-aN");
    }

    [Test]
    [KnownBug(Issues.CheckoutBeforeCheckinAccepted)]
    public async Task CreateBooking_WithCheckoutBeforeCheckin_IsAccepted_InsteadOfRejected()
    {
        var booking = BookingBuilder.Valid();
        var reversed = booking with
        {
            Bookingdates = new BookingDates(booking.Bookingdates.Checkout, booking.Bookingdates.Checkin),
        };

        var response = await Api.CreateBookingAsync(reversed);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Track(response.As<CreatedBooking>().Bookingid);
    }

    private static string ToXml(Booking booking) =>
        new XElement("booking",
            new XElement("firstname", booking.Firstname),
            new XElement("lastname", booking.Lastname),
            new XElement("totalprice", booking.Totalprice),
            new XElement("depositpaid", booking.Depositpaid ? "true" : "false"),
            new XElement("bookingdates",
                new XElement("checkin", booking.Bookingdates.Checkin),
                new XElement("checkout", booking.Bookingdates.Checkout)),
            new XElement("additionalneeds", booking.Additionalneeds)).ToString();
}
