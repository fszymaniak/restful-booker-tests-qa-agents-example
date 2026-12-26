using System.Globalization;
using RestfulBooker.Ui.Tests.Infrastructure;
using RestfulBooker.Ui.Tests.Pages;

namespace RestfulBooker.Ui.Tests;

[TestFixture]
public sealed class ReservationTests : UiTestBase
{
    private const int CleaningFee = 25;
    private const int ServiceFee = 15;
    private const int OneNightLabelIssue = 17;
    private const int DoubleBookingCrashIssue = 18;

    private RoomApi? roomApi;
    private int? ownRoomId;

    [TearDown]
    public async Task DeleteOwnRoom()
    {
        if (roomApi is null)
        {
            return;
        }

        if (ownRoomId is { } roomId)
        {
            await roomApi.DeleteRoomAsync(roomId);
        }

        await roomApi.DisposeAsync();
        (roomApi, ownRoomId) = (null, null);
    }

    [Test]
    [Category("Smoke")]
    [Category("E2E")]
    public async Task ReserveRoom_WithValidGuest_ConfirmsTheBookedDates()
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights: 2);
        var reservation = await OpenOwnRoomAsync(checkIn, checkOut);

        await reservation.OpenGuestFormAsync();
        await reservation.SubmitGuestAsync(Guest.Random());

        await Expect(reservation.Confirmation).ToBeVisibleAsync();
        await Expect(reservation.Confirmation).ToContainTextAsync($"{ReservationPage.Iso(checkIn)} - {ReservationPage.Iso(checkOut)}");
    }

    [Test]
    [Category("E2E")]
    public async Task Calendar_AfterReservation_ShowsTheBookedDatesAsUnavailable()
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights: 2);
        var booking = await OpenOwnRoomAsync(checkIn, checkOut);
        await booking.OpenGuestFormAsync();
        await booking.SubmitGuestAsync(Guest.Random());
        await Expect(booking.Confirmation).ToBeVisibleAsync();

        // A fresh visit for other dates: the calendar must now block the booked stay.
        var (otherCheckIn, otherCheckOut) = TestData.FutureStay(nights: 1);
        var later = await OpenOwnRoomAsync(otherCheckIn, otherCheckOut);
        await later.ShowMonthAsync(checkIn);

        await Expect(later.UnavailableInWeekOf(checkIn)).Not.ToHaveCountAsync(0);
    }

    [Test]
    [Category("E2E")]
    [KnownBug(DoubleBookingCrashIssue)]
    [Description("The backend correctly refuses the second booking (409), but the page crashes with a JavaScript error instead of telling the guest.")]
    public async Task ReserveRoom_ForDatesAlreadyBooked_IsRefused_ButThePageCrashes()
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights: 2);
        var first = await OpenOwnRoomAsync(checkIn, checkOut);
        await first.OpenGuestFormAsync();
        await first.SubmitGuestAsync(Guest.Random());
        await Expect(first.Confirmation).ToBeVisibleAsync();

        var second = await OpenOwnRoomAsync(checkIn, checkOut);
        await second.OpenGuestFormAsync();
        var refusal = await Page.RunAndWaitForResponseAsync(
            () => second.SubmitGuestAsync(Guest.Random()),
            r => r.Request.Method == "POST" && r.Url.EndsWith("/ui-api/booking", StringComparison.Ordinal));

        refusal.Status.ShouldBe(409, "the backend refuses overlapping dates; that part is correct");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "This page couldn’t load" })).ToBeVisibleAsync();
        await Expect(second.Confirmation).Not.ToBeVisibleAsync();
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

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(7)]
    public async Task PriceSummary_IsRoomPriceTimesNightsPlusFees(int nights)
    {
        var (nightly, reservation) = await OpenFirstRoomWithPriceAsync(nights);
        var expectedTotal = (nightly * nights) + CleaningFee + ServiceFee;

        await Expect(reservation.PriceSummary).ToContainTextAsync($"£{nightly} x {nights} nights£{nightly * nights}");
        await Expect(reservation.PriceSummary).ToContainTextAsync($"Total£{expectedTotal}");
    }

    [Test]
    [KnownBug(OneNightLabelIssue)]
    [Description("A one-night stay is summarised as \"1 nights\".")]
    public async Task PriceSummary_ForOneNight_SaysNights_InsteadOfNight()
    {
        var (nightly, reservation) = await OpenFirstRoomWithPriceAsync(nights: 1);

        await Expect(reservation.PriceSummary).ToContainTextAsync($"£{nightly} x 1 nights£{nightly}");
        await Expect(reservation.PriceSummary).ToContainTextAsync($"Total£{nightly + CleaningFee + ServiceFee}");
    }

    /// <summary>
    /// Opens the reservation page of the first room. The expected nightly rate comes from the
    /// room list on the home page, not from the reservation page under test.
    /// </summary>
    private async Task<(int Nightly, ReservationPage Page)> OpenFirstRoomWithPriceAsync(int nights)
    {
        var home = await new HomePage(Page).OpenAsync();
        var roomId = await home.FirstRoomIdAsync();
        var nightly = await home.NightlyPriceOnCardAsync(roomId);
        var (checkIn, checkOut) = TestData.FutureStay(nights);
        return (nightly, await new ReservationPage(Page).OpenAsync(roomId, checkIn, checkOut));
    }

    /// <summary>
    /// For tests that book: opens the home page, then the reservation page of a room created for
    /// this test only, so its random dates cannot clash with bookings left by other tests or runs.
    /// </summary>
    private async Task<ReservationPage> OpenOwnRoomAsync(DateOnly checkIn, DateOnly checkOut)
    {
        if (ownRoomId is null)
        {
            roomApi = await RoomApi.LoginAsync(Playwright);
            ownRoomId = await roomApi.CreateRoomAsync();
        }

        await new HomePage(Page).OpenAsync();
        return await new ReservationPage(Page).OpenAsync(ownRoomId.Value, checkIn, checkOut);
    }

    private async Task<ReservationPage> OpenFirstRoomAsync(DateOnly checkIn, DateOnly checkOut)
    {
        var home = await new HomePage(Page).OpenAsync();
        var roomId = await home.FirstRoomIdAsync();
        return await new ReservationPage(Page).OpenAsync(roomId, checkIn, checkOut);
    }
}
