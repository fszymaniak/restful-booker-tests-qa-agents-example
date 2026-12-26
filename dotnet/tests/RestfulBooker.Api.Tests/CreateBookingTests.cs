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
        created.Booking.ShouldBeEquivalentTo(booking);
    }

    [Test]
    public async Task CreateBooking_ThenGet_ReturnsTheSameBooking()
    {
        var created = await CreateBookingAsync();

        await ShouldBeStoredAsync(created.Bookingid, created.Booking);
    }

    [Test]
    public async Task CreateBooking_WithoutAdditionalNeeds_IsAccepted()
    {
        var booking = BookingBuilder.Valid() with { Additionalneeds = null };

        var created = await CreateBookingAsync(booking);

        created.Booking.Additionalneeds.ShouldBeNull();
    }

    [Test]
    public async Task CreateBooking_WithXml_StoresEveryField()
    {
        // depositpaid=true on purpose: false is broken in XML, see the KnownBug test below.
        var booking = BookingBuilder.Valid() with { Depositpaid = true };

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToXml(booking), MediaTypes.TextXml, MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        var root = XDocument.Parse(response.Body).Root!;
        root.Name.LocalName.ShouldBe("created-booking");
        var id = int.Parse(root.Element("bookingid")!.Value, CultureInfo.InvariantCulture);
        Track(id);
        FromXml(root.Element("booking")!).ShouldBeEquivalentTo(booking);
        await ShouldBeStoredAsync(id, booking);
    }

    [Test]
    [KnownBug(Issues.XmlDepositPaidFalseStoredAsTrue)]
    [Description("In XML every depositpaid value, including false, is stored as true. The same value in JSON is stored correctly.")]
    public async Task CreateBooking_WithXmlDepositPaidFalse_StoresTrue_InsteadOfFalse()
    {
        var booking = BookingBuilder.Valid() with { Depositpaid = false };

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToXml(booking), MediaTypes.TextXml, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        await ShouldBeStoredAsync(created.Bookingid, booking with { Depositpaid = true });
    }

    [Test]
    public async Task CreateBooking_WithFormUrlEncodedBody_AndJsonAccept_StoresTheBooking()
    {
        // depositpaid=true on purpose: false is broken in forms, see the KnownBug test below.
        var booking = BookingBuilder.Valid() with { Depositpaid = true, Additionalneeds = null };

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToForm(booking), MediaTypes.FormUrlEncoded, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        await ShouldBeStoredAsync(created.Bookingid, booking);
    }

    [Test]
    [KnownBug(Issues.FormDepositPaidFalseStoredAsTrue)]
    [Description("In a form-urlencoded body depositpaid=false is stored as true, as in XML (#16). The same value in JSON is stored correctly.")]
    public async Task CreateBooking_WithFormUrlEncodedDepositPaidFalse_StoresTrue_InsteadOfFalse()
    {
        var booking = BookingBuilder.Valid() with { Depositpaid = false, Additionalneeds = null };

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToForm(booking), MediaTypes.FormUrlEncoded, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        await ShouldBeStoredAsync(created.Bookingid, booking with { Depositpaid = true });
    }

    [Test]
    public async Task CreateBooking_WithMalformedJson_Returns400()
    {
        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", "{not json", MediaTypes.Json, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Body.ShouldBe("Bad Request");
    }

    [Test]
    [KnownBug(Issues.FormUrlEncodedResponseIsBroken)]
    [Description("Docs list application/x-www-form-urlencoded responses. Asking for one returns a JavaScript error text, although the booking IS stored.")]
    public async Task CreateBooking_WithFormUrlEncodedAccept_ReturnsErrorText_ButStoresTheBooking()
    {
        var booking = BookingBuilder.Valid();

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToForm(booking), MediaTypes.FormUrlEncoded, MediaTypes.FormUrlEncoded);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Body.ShouldBe("formurlencoded is not a function");
        var ids = await IdsByLastnameAsync(booking.Lastname);
        ids.ToList().ForEach(Track);
        ids.Length.ShouldBe(1, "the booking is stored even though the response is an error");
    }

    [Test]
    [KnownBug(Issues.UnsupportedAcceptReturns418ButStores)]
    [Description("An unsupported Accept answers 418 I'm a Teapot, yet the booking is stored: the client sees an error for a write that happened.")]
    public async Task CreateBooking_WithUnsupportedAccept_Returns418_ButStoresTheBooking()
    {
        var booking = BookingBuilder.Valid();

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", System.Text.Json.JsonSerializer.Serialize(booking, Json.Strict),
            MediaTypes.Json, "text/plain");

        ((int)response.StatusCode).ShouldBe(418);
        response.Body.ShouldBe("I'm a Teapot");
        var ids = await IdsByLastnameAsync(booking.Lastname);
        ids.ToList().ForEach(Track);
        ids.Length.ShouldBe(1, "the booking is stored even though the response is an error");
    }

    [Test]
    [KnownBug(Issues.XmlWithCharsetReturns500)]
    [Description("The same XML body that works with 'text/xml' fails once the standard charset parameter is added.")]
    public async Task CreateBooking_WithXmlAndCharsetParameter_Returns500_InsteadOfCreating()
    {
        var booking = BookingBuilder.Valid();

        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", ToXml(booking),
            MediaTypes.TextXml + "; charset=utf-8", MediaTypes.Xml);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Body.ShouldBe("Internal Server Error");
        (await IdsByLastnameAsync(booking.Lastname)).ShouldBeEmpty();
    }

    [TestCase("""{"firstname":"Jim"}""", TestName = "CreateBooking_WithOnlyFirstname_Returns500_InsteadOf400")]
    [TestCase("{}", TestName = "CreateBooking_WithEmptyObject_Returns500_InsteadOf400")]
    [TestCase("""{"firstname":"Jim","lastname":"Brown","totalprice":1,"depositpaid":true}""", TestName = "CreateBooking_WithoutBookingDates_Returns500_InsteadOf400")]
    [KnownBug(Issues.MissingFieldsReturn500)]
    public async Task CreateBooking_WithMissingRequiredFields(string body)
    {
        var response = await Api.SendRawAsync(HttpMethod.Post, "booking", body, MediaTypes.Json, MediaTypes.Json);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Body.ShouldBe("Internal Server Error");
    }

    [Test]
    [KnownBug(Issues.DecimalPriceIsTruncated)]
    [Description("totalprice is documented as a Number; 10.75 is stored as 10.")]
    public async Task CreateBooking_WithDecimalPrice_TruncatesIt_InsteadOfStoringIt()
    {
        var created = await CreateBookingAsync(BookingBuilder.Valid() with { Totalprice = 10.75m });

        created.Booking.Totalprice.ShouldBe(10m);
        (await Api.GetBookingAsync(created.Bookingid)).As<Booking>().Totalprice.ShouldBe(10m);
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
    public async Task CreateBooking_WithCheckoutBeforeCheckin_IsStoredAsSent_InsteadOfRejected()
    {
        var booking = BookingBuilder.Valid();
        var reversed = booking with
        {
            Bookingdates = new BookingDates(booking.Bookingdates.Checkout, booking.Bookingdates.Checkin),
        };

        var response = await Api.CreateBookingAsync(reversed);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var created = response.As<CreatedBooking>();
        Track(created.Bookingid);
        await ShouldBeStoredAsync(created.Bookingid, reversed);
    }

    internal static string ToXml(Booking booking) =>
        new XElement("booking",
            new XElement("firstname", booking.Firstname),
            new XElement("lastname", booking.Lastname),
            new XElement("totalprice", booking.Totalprice),
            new XElement("depositpaid", booking.Depositpaid ? "true" : "false"),
            new XElement("bookingdates",
                new XElement("checkin", booking.Bookingdates.Checkin),
                new XElement("checkout", booking.Bookingdates.Checkout)),
            new XElement("additionalneeds", booking.Additionalneeds)).ToString();

    internal static Booking FromXml(XElement booking) => new(
        Firstname: booking.Element("firstname")!.Value,
        Lastname: booking.Element("lastname")!.Value,
        Totalprice: decimal.Parse(booking.Element("totalprice")!.Value, CultureInfo.InvariantCulture),
        Depositpaid: bool.Parse(booking.Element("depositpaid")!.Value),
        Bookingdates: new BookingDates(
            booking.Element("bookingdates")!.Element("checkin")!.Value,
            booking.Element("bookingdates")!.Element("checkout")!.Value),
        Additionalneeds: booking.Element("additionalneeds")?.Value);

    private static string ToForm(Booking booking)
    {
        var form = $"firstname={booking.Firstname}&lastname={booking.Lastname}&totalprice={booking.Totalprice}"
                 + $"&depositpaid={(booking.Depositpaid ? "true" : "false")}"
                 + $"&bookingdates%5Bcheckin%5D={booking.Bookingdates.Checkin}&bookingdates%5Bcheckout%5D={booking.Bookingdates.Checkout}";
        return booking.Additionalneeds is null ? form : form + $"&additionalneeds={Uri.EscapeDataString(booking.Additionalneeds)}";
    }
}
