using System.Globalization;
using RestfulBooker.Ui.Tests.Infrastructure;
using RestfulBooker.Ui.Tests.Pages;

namespace RestfulBooker.Ui.Tests;

[TestFixture]
public sealed class ReservationTests : UiTestBase
{
    private const int CleaningFee = 25;
    private const int ServiceFee = 15;

    [Test]
    [Category("Smoke")]
    [Category("E2E")]
    public async Task ReserveRoom_WithValidGuest_ConfirmsTheBookedDates()
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights: 2);
        var reservation = await OpenFirstRoomAsync(checkIn, checkOut);

        await reservation.OpenGuestFormAsync();
        await reservation.SubmitGuestAsync(Guest.Random());

        await Expect(reservation.Confirmation).ToBeVisibleAsync();
        await Expect(reservation.Confirmation).ToContainTextAsync($"{ReservationPage.Iso(checkIn)} - {ReservationPage.Iso(checkOut)}");
    }

    [Test]
    public async Task ReserveRoom_WithEmptyGuestForm_ShowsValidationErrors()
    {
        var (checkIn, checkOut) = TestData.FutureStay();
        var reservation = await OpenFirstRoomAsync(checkIn, checkOut);

        await reservation.OpenGuestFormAsync();
        await reservation.ReserveNowButton.ClickAsync();

        await Expect(reservation.ValidationAlert).ToContainTextAsync("Firstname should not be blank");
        await Expect(reservation.ValidationAlert).ToContainTextAsync("Lastname should not be blank");
        await Expect(reservation.ValidationAlert).ToContainTextAsync("size must be between 11 and 21");
        await Expect(reservation.Confirmation).Not.ToBeVisibleAsync();
    }

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(7)]
    public async Task PriceSummary_IsNightlyRateTimesNightsPlusFees(int nights)
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights);
        var reservation = await OpenFirstRoomAsync(checkIn, checkOut);

        var nightly = await NightlyRateAsync();
        var expectedTotal = (nightly * nights) + CleaningFee + ServiceFee;

        await Expect(reservation.PriceSummary).ToContainTextAsync($"£{nightly} x {nights} nights£{nightly * nights}");
        await Expect(reservation.PriceSummary).ToContainTextAsync($"Total£{expectedTotal}");
    }

    private async Task<ReservationPage> OpenFirstRoomAsync(DateOnly checkIn, DateOnly checkOut)
    {
        var home = await new HomePage(Page).OpenAsync();
        var roomId = await home.FirstRoomIdAsync();
        return await new ReservationPage(Page).OpenAsync(roomId, checkIn, checkOut);
    }

    private async Task<int> NightlyRateAsync()
    {
        // "£100" next to "per night" in the booking card.
        var text = await Page.Locator(".booking-card .fs-2").First.InnerTextAsync();
        return int.Parse(text.TrimStart('£'), CultureInfo.InvariantCulture);
    }
}
