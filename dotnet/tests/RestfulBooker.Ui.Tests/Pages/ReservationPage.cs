using System.Globalization;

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
        await page.GotoAsync($"/reservation/{roomId}?checkin={Iso(checkIn)}&checkout={Iso(checkOut)}");
        return this;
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

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

public sealed record Guest(string FirstName, string LastName, string Email, string Phone)
{
    public static Guest Random() => new(TestData.FirstName(), TestData.UniqueTag(), TestData.Email(), TestData.Phone());
}
