using System.Text.Json;

namespace RestfulBooker.Ui.Tests.Infrastructure;

/// <summary>
/// Creates and deletes a room through the site's admin API, outside the page under test.
/// Tests that book give themselves their own room, so their random dates never clash with
/// bookings left behind by other tests or earlier runs. These requests do not go through the
/// page's routes, so a mutant never rewrites them.
/// </summary>
internal sealed class RoomApi(IAPIRequestContext api) : IAsyncDisposable
{
    private static readonly string[] Features = ["WiFi"];

    public static async Task<RoomApi> LoginAsync(IPlaywright playwright)
    {
        var api = await playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.UiBaseUrl.ToString() });
        var login = await api.PostAsync("ui-api/auth/login", new()
        {
            DataObject = new { username = TestSettings.UiAdminUsername, password = TestSettings.UiAdminPassword },
        });
        login.Status.ShouldBe(200, "admin login for the test room");
        var token = (await login.JsonAsync())!.Value.GetProperty("token").GetString();
        await api.DisposeAsync();

        return new RoomApi(await playwright.APIRequest.NewContextAsync(new()
        {
            BaseURL = TestSettings.UiBaseUrl.ToString(),
            ExtraHTTPHeaders = new Dictionary<string, string> { ["Cookie"] = $"token={token}" },
        }));
    }

    /// <summary>Creates a uniquely named room and returns its id.</summary>
    public async Task<int> CreateRoomAsync()
    {
        var name = TestData.UniqueTag();
        var created = await api.PostAsync("ui-api/room", new()
        {
            DataObject = new
            {
                roomName = name, type = "Double", accessible = false, roomPrice = "150",
                features = Features, description = "Room for one UI test", image = "/images/room2.jpg",
            },
        });
        created.Status.ShouldBe(200, "creating the test room");

        var rooms = (await (await api.GetAsync("ui-api/room")).JsonAsync())!.Value.GetProperty("rooms");
        return rooms.EnumerateArray()
            .Single(r => r.GetProperty("roomName").GetString() == name)
            .GetProperty("roomid").GetInt32();
    }

    public async Task DeleteRoomAsync(int roomId)
    {
        var deleted = await api.DeleteAsync($"ui-api/room/{roomId}");
        if (deleted.Status != 200)
        {
            TestContext.Progress.WriteLine($"Clean-up could not delete room {roomId}: {deleted.Status}");
        }
    }

    public ValueTask DisposeAsync() => api.DisposeAsync();
}
