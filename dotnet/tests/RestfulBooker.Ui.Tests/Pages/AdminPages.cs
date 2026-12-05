namespace RestfulBooker.Ui.Tests.Pages;

public sealed class AdminLoginPage(IPage page)
{
    public ILocator Alert => page.Locator(".alert");

    public async Task<AdminLoginPage> OpenAsync()
    {
        await page.GotoAsync("/admin");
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

    public ILocator Room(string roomName) => Rooms.Filter(new() { Has = page.Locator($"#roomName{roomName}") });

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

    public Task DeleteRoomAsync(string roomName) =>
        // The delete control is an icon-font glyph. When the icon font is not loaded
        // (blocked CDN) it has no size and cannot be clicked like a user would,
        // so the click event is dispatched to it directly.
        Room(roomName).Locator(".roomDelete").DispatchEventAsync("click");
}

public sealed record Room(string Name, string Type, bool Accessible, int Price, IReadOnlyList<string> Features)
{
    /// <summary>A room with a unique name. The admin form is shared by everyone using the demo.</summary>
    public static Room Random() =>
        new(Name: "Q" + System.Random.Shared.Next(10_000, 99_999), Type: "Family", Accessible: true,
            Price: System.Random.Shared.Next(50, 500), Features: ["WiFi", "Views"]);
}

public sealed class AdminMessagesPage(IPage page)
{
    public async Task<AdminMessagesPage> OpenAsync()
    {
        await page.GotoAsync("/admin/message");
        return this;
    }

    public ILocator MessageFrom(string name) =>
        page.Locator(".detail", new() { Has = page.GetByText(name, new() { Exact = true }) });
}
