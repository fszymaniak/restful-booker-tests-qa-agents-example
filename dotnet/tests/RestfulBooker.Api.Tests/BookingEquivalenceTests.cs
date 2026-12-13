using RestfulBooker.Api.Client;

namespace RestfulBooker.Api.Tests;

/// <summary>
/// No network: the API tests compare whole bookings with <c>ShouldBeEquivalentTo</c>
/// because its failure message names the wrong field. That is only safe while it is
/// exactly as strict as the record's <c>Equals</c>; these cases pin that down.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class BookingEquivalenceTests
{
    private static readonly Booking Expected =
        new("Jim", "Brown", 150m, true, new BookingDates("2018-01-01", "2019-01-01"), "Breakfast");

    private static IEnumerable<TestCaseData> Cases()
    {
        // "with { }" makes a new instance, so no case passes on reference equality alone.
        yield return Case(Expected with { }, equal: true, "Identical");
        yield return Case(Expected with { Totalprice = 150.00m }, equal: true, "DecimalScaleIgnored");
        yield return Case(Expected with { Bookingdates = new BookingDates("2018-01-01", "2019-01-02") }, equal: false, "NestedCheckoutDiffers");
        yield return Case(Expected with { Bookingdates = new BookingDates("2018-01-02", "2019-01-01") }, equal: false, "NestedCheckinDiffers");
        yield return Case(Expected with { Additionalneeds = null }, equal: false, "AdditionalneedsNull");
        yield return Case(Expected with { Additionalneeds = "" }, equal: false, "AdditionalneedsEmpty");
        yield return Case(Expected with { Totalprice = null }, equal: false, "TotalpriceNull");
        yield return Case(Expected with { Firstname = "jim" }, equal: false, "FirstnameLetterCase");
        yield return Case(Expected with { Depositpaid = false }, equal: false, "DepositpaidDiffers");
    }

    private static TestCaseData Case(Booking actual, bool equal, string name) =>
        new TestCaseData(actual, equal).SetName($"Equivalence_MatchesRecordEquals_{name}");

    [TestCaseSource(nameof(Cases))]
    public void Equivalence_MatchesRecordEquals(Booking actual, bool equal)
    {
        actual.Equals(Expected).ShouldBe(equal, "record Equals");

        if (equal)
        {
            Should.NotThrow(() => actual.ShouldBeEquivalentTo(Expected));
        }
        else
        {
            Should.Throw<ShouldAssertException>(() => actual.ShouldBeEquivalentTo(Expected));
        }
    }

    [Test]
    public void Equivalence_BothNullTotalprice_Passes()
    {
        var expected = Expected with { Totalprice = null };
        var actual = Expected with { Totalprice = null };

        actual.Equals(expected).ShouldBeTrue();
        Should.NotThrow(() => actual.ShouldBeEquivalentTo(expected));
    }
}
