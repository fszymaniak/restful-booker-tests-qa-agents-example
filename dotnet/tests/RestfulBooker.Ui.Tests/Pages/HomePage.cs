using System.Text.RegularExpressions;

namespace RestfulBooker.Ui.Tests.Pages;

/// <summary>The public front page of the B&amp;B: room list and contact form.</summary>
public sealed partial class HomePage(IPage page)
{
    public ILocator RoomCards => page.Locator(".room-card");

    public ILocator ContactSection => page.Locator("#contact");

    public ILocator ContactAlerts => ContactSection.Locator(".alert");

    public async Task<HomePage> OpenAsync()
    {
        await page.GotoAsync(string.Empty);
        return this;
    }

    /// <summary>The id of the first room listed, read from its "Book now" link (rooms change on the shared demo).</summary>
    public async Task<int> FirstRoomIdAsync()
    {
        var href = await RoomCards.First.GetByRole(AriaRole.Link, new() { Name = "Book now" }).GetAttributeAsync("href")
            ?? throw new InvalidOperationException("The first room has no booking link.");
        return int.Parse(RoomIdPattern().Match(href).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Nightly price shown on the room's card in the public room list, e.g. 100 for "£100 per night".</summary>
    public async Task<int> NightlyPriceOnCardAsync(int roomId)
    {
        var card = RoomCards.Filter(new() { Has = page.Locator($"a[href^='/reservation/{roomId}?']") });
        var text = await card.Locator(".card-footer .fw-bold").First.InnerTextAsync();
        return int.Parse(PricePattern().Match(text).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    public async Task SendMessageAsync(ContactMessage message)
    {
        await page.GetByTestId("ContactName").FillAsync(message.Name);
        await page.GetByTestId("ContactEmail").FillAsync(message.Email);
        await page.GetByTestId("ContactPhone").FillAsync(message.Phone);
        await page.GetByTestId("ContactSubject").FillAsync(message.Subject);
        await page.GetByTestId("ContactDescription").FillAsync(message.Body);
        await SubmitContactFormAsync();
    }

    public Task SubmitContactFormAsync() =>
        ContactSection.GetByRole(AriaRole.Button, new() { Name = "Submit" }).ClickAsync();

    [GeneratedRegex(@"/reservation/(\d+)")]
    private static partial Regex RoomIdPattern();

    [GeneratedRegex(@"£(\d+)")]
    private static partial Regex PricePattern();
}

public sealed record ContactMessage(string Name, string Email, string Phone, string Subject, string Body)
{
    public static ContactMessage Random()
    {
        var tag = TestData.UniqueTag();
        return new ContactMessage(
            Name: $"{TestData.FirstName()} {tag}",
            Email: TestData.Email(),
            Phone: TestData.Phone(),
            Subject: $"Question {tag}",
            Body: TestData.Sentence(minLength: 30));
    }
}
