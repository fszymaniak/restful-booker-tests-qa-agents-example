namespace RestfulBooker.Ui.Tests.Pages;

public sealed class AdminLoginPage(IPage page)
{
    public ILocator Alert => page.Locator(".alert");

    public async Task<AdminLoginPage> OpenAsync()
    {
        await page.GotoAsync("admin");
        return this;
    }

    public async Task LoginAsync(string username, string password)
    {
        await page.Locator("#username").FillAsync(username);
        await page.Locator("#password").FillAsync(password);
        await page.Locator("#doLogin").ClickAsync();
    }

    public async Task<AdminRoomsPage> LoginAsAdminAsync()
    {
        await OpenAsync();
        await LoginAsync(TestSettings.UiAdminUsername, TestSettings.UiAdminPassword);
        await page.WaitForURLAsync("**/admin/rooms");
        return new AdminRoomsPage(page);
    }
}

public sealed class AdminRoomsPage(IPage page)
{
    public ILocator Rooms => page.GetByTestId("roomlisting");

    public ILocator Room(string roomName) => Rooms.Filter(new() { Has = page.Locator($"[id='roomName{roomName}']") });

    /// <summary>The price cell of a room row; its id is "roomPrice" + the price.</summary>
    public ILocator PriceCell(string roomName) => Room(roomName).Locator("[id^='roomPrice']");

    public ILocator AccessibleCell(string roomName) => Room(roomName).Locator("[id^='accessible']");

    public ILocator TypeCell(string roomName) => Room(roomName).Locator("[id^='type']");

    public ILocator DetailsCell(string roomName) => Room(roomName).Locator("[id^='details']");

    public async Task CreateRoomAsync(Room room)
    {
        await page.GetByTestId("roomName").FillAsync(room.Name);
        await page.Locator("#type").SelectOptionAsync(room.Type);
        await page.Locator("#accessible").SelectOptionAsync(room.Accessible ? "true" : "false");
        await page.Locator("#roomPrice").FillAsync(room.Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var feature in room.Features)
        {
            await page.Locator($"input[name=featureCheck][value='{feature}']").CheckAsync();
        }

        await page.Locator("#createRoom").ClickAsync();
    }

    public Task DeleteRoomAsync(string roomName) => IconClick.ClickAsync(Room(roomName).Locator(".roomDelete"));

    /// <summary>Best-effort removal for clean-up: never throws, so it cannot hide the test's own failure.</summary>
    public async Task TryDeleteRoomAsync(string roomName)
    {
        try
        {
            if (await Room(roomName).CountAsync() > 0)
            {
                await DeleteRoomAsync(roomName);
            }
        }
        catch (PlaywrightException e)
        {
            TestContext.Progress.WriteLine($"Clean-up could not delete room {roomName}: {e.Message}");
        }
    }
}

public sealed record Room(string Name, string Type, bool Accessible, int Price, IReadOnlyList<string> Features)
{
    /// <summary>
    /// A room with a unique name (the admin form is shared by everyone using the demo),
    /// and a price that cannot appear inside that name.
    /// </summary>
    public static Room Random() =>
        new(Name: TestData.UniqueTag(), Type: "Family", Accessible: false,
            Price: System.Random.Shared.Next(100, 999), Features: ["WiFi", "Views"]);
}

public sealed class AdminMessagesPage(IPage page)
{
    public async Task<AdminMessagesPage> OpenAsync()
    {
        await page.GotoAsync("admin/message");
        return this;
    }

    public ILocator MessageFrom(string name) =>
        page.Locator(".detail", new() { Has = page.GetByText(name, new() { Exact = true }) });

    public Task DeleteMessageFromAsync(string name) =>
        IconClick.ClickAsync(MessageFrom(name).Locator("[data-testid^='DeleteMessage']"));
}

/// <summary>
/// The admin delete controls are icon-font glyphs (Font Awesome from a CDN).
/// A real click is used whenever the glyph has a size; only when the font did not load
/// (zero-size element, e.g. a network that blocks the CDN) the click event is dispatched.
/// </summary>
internal static class IconClick
{
    public static async Task ClickAsync(ILocator icon)
    {
        var box = await icon.BoundingBoxAsync();
        if (box is { Width: > 0, Height: > 0 })
        {
            await icon.ClickAsync();
        }
        else
        {
            TestContext.Progress.WriteLine("Icon has no size (icon font not loaded); dispatching the click event.");
            await icon.DispatchEventAsync("click");
        }
    }
}
