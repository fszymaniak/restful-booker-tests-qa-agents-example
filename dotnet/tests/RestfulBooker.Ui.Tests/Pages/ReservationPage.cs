using System.Globalization;
using System.Text.RegularExpressions;

namespace RestfulBooker.Ui.Tests.Pages;

/// <summary>/reservation/{roomId}: calendar, price summary and the guest form.</summary>
public sealed class ReservationPage(IPage page)
{
    public ILocator ReserveNowButton => page.GetByRole(AriaRole.Button, new() { Name = "Reserve Now" });

    public ILocator PriceSummary => page.Locator(".card", new() { Has = page.GetByRole(AriaRole.Heading, new() { Name = "Price Summary" }) }).Last;

    public ILocator ValidationAlert => page.Locator(".alert-danger");

    public ILocator Confirmation => page.Locator(".booking-card", new() { HasText = "Booking Confirmed" });

    public async Task<ReservationPage> OpenAsync(int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        await page.GotoAsync($"reservation/{roomId}?checkin={Iso(checkIn)}&checkout={Iso(checkOut)}");
        return this;
    }

    public ILocator CalendarMonth => page.Locator(".rbc-toolbar-label");

    /// <summary>Pages the availability calendar forward to the month of <paramref name="date"/>.</summary>
    public async Task ShowMonthAsync(DateOnly date)
    {
        await CalendarMonth.WaitForAsync();
        var shown = DateOnly.ParseExact(await CalendarMonth.InnerTextAsync(), MonthFormat, CultureInfo.InvariantCulture);
        var clicks = ((date.Year - shown.Year) * 12) + date.Month - shown.Month;
        for (var i = 0; i < clicks; i++)
        {
            await page.GetByRole(AriaRole.Button, new() { Name = "Next", Exact = true }).ClickAsync();
        }

        await Assertions.Expect(CalendarMonth).ToHaveTextAsync(date.ToString(MonthFormat, CultureInfo.InvariantCulture));
    }

    /// <summary>"Unavailable" events in the calendar week that contains <paramref name="date"/> (of the month shown).</summary>
    public ILocator UnavailableInWeekOf(DateOnly date)
    {
        var day = page.Locator(".rbc-date-cell:not(.rbc-off-range)", new()
        {
            HasTextRegex = new Regex($"^{date.Day:00}$", RegexOptions.None, TimeSpan.FromSeconds(1)),
        });
        return page.Locator(".rbc-month-row", new() { Has = day }).Locator(".rbc-event", new() { HasText = "Unavailable" });
    }

    /// <summary>The first click on "Reserve Now" only reveals the guest form.</summary>
    public async Task OpenGuestFormAsync()
    {
        await ReserveNowButton.ClickAsync();
        await page.Locator("input[name=firstname]").WaitForAsync();
    }

    public async Task SubmitGuestAsync(Guest guest)
    {
        await page.Locator("input[name=firstname]").FillAsync(guest.FirstName);
        await page.Locator("input[name=lastname]").FillAsync(guest.LastName);
        await page.Locator("input[name=email]").FillAsync(guest.Email);
        await page.Locator("input[name=phone]").FillAsync(guest.Phone);
        await ReserveNowButton.ClickAsync();
    }

    private const string MonthFormat = "MMMM yyyy";

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed record Guest(string FirstName, string LastName, string Email, string Phone)
{
    public static Guest Random() => new(TestData.FirstName(), TestData.UniqueTag(), TestData.Email(), TestData.Phone());
}
