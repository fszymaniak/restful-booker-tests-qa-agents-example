using System.Text.Json;
using RestfulBooker.Api.Client;

namespace RestfulBooker.Api.Tests;

/// <summary>
/// No network: proves that <see cref="Json.Strict"/> really rejects contract drift,
/// which every typed read in the API tests relies on.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ContractStrictnessTests
{
    private const string ValidBooking =
        """{"firstname":"Jim","lastname":"Brown","totalprice":111,"depositpaid":true,"bookingdates":{"checkin":"2018-01-01","checkout":"2019-01-01"},"additionalneeds":"Breakfast"}""";

    [Test]
    public void ValidBooking_Deserializes()
    {
        var booking = JsonSerializer.Deserialize<Booking>(ValidBooking, Json.Strict)!;

        booking.ShouldBeEquivalentTo(new Booking("Jim", "Brown", 111, true, new BookingDates("2018-01-01", "2019-01-01"), "Breakfast"));
    }

    [TestCase("\"firstname\":\"Jim\"", "\"Firstname\":\"Jim\"", TestName = "Strict_RejectsRenamedLetterCase")]
    [TestCase("\"totalprice\":111", "\"totalprice\":\"111\"", TestName = "Strict_RejectsNumberSentAsString")]
    [TestCase("\"firstname\":\"Jim\"", "\"firstname\":null", TestName = "Strict_RejectsNullInNonNullableField")]
    [TestCase("\"firstname\":\"Jim\",", "", TestName = "Strict_RejectsMissingRequiredField")]
    [TestCase("\"additionalneeds\":\"Breakfast\"", "\"additionalneeds\":\"Breakfast\",\"extra\":1", TestName = "Strict_RejectsUnknownField")]
    [TestCase("\"depositpaid\":true", "\"depositpaid\":\"true\"", TestName = "Strict_RejectsBooleanSentAsString")]
    public void Strict_RejectsContractDrift(string original, string drifted)
    {
        var json = ValidBooking.Replace(original, drifted, StringComparison.Ordinal);
        json.ShouldNotBe(ValidBooking);

        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Booking>(json, Json.Strict));
    }

    [TestCase("application/json", true)]
    [TestCase("Application/JSON", true)]
    [TestCase("text/plain", false)]
    [TestCase(null, false)]
    public void As_RequiresTheJsonMediaType(string? mediaType, bool accepted)
    {
        var response = new ApiResponse { StatusCode = System.Net.HttpStatusCode.OK, Body = ValidBooking, MediaType = mediaType };

        if (accepted)
        {
            response.As<Booking>().Firstname.ShouldBe("Jim");
        }
        else
        {
            Should.Throw<InvalidOperationException>(() => response.As<Booking>()).Message.ShouldContain("application/json");
        }
    }

    [Test]
    public void Strict_AcceptsNullPrice_BecauseTheApiCanReturnIt()
    {
        var json = ValidBooking.Replace("\"totalprice\":111", "\"totalprice\":null", StringComparison.Ordinal);

        JsonSerializer.Deserialize<Booking>(json, Json.Strict)!.Totalprice.ShouldBeNull();
    }
}
