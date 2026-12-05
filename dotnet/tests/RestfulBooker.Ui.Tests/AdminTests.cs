using RestfulBooker.Ui.Tests.Infrastructure;
using RestfulBooker.Ui.Tests.Pages;

namespace RestfulBooker.Ui.Tests;

[TestFixture]
public sealed class AdminTests : UiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task AdminLogin_WithValidCredentials_OpensRoomManagement()
    {
        var rooms = await new AdminLoginPage(Page).LoginAsAdminAsync();

        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Rooms" })).ToBeVisibleAsync();
        await Expect(rooms.Rooms.First).ToBeVisibleAsync();
    }

    [TestCase("admin", "wrong-password")]
    [TestCase("nobody", "password")]
    public async Task AdminLogin_WithInvalidCredentials_ShowsError(string username, string password)
    {
        var login = await new AdminLoginPage(Page).OpenAsync();

        await login.LoginAsync(username, password);

        await Expect(login.Alert).ToHaveTextAsync("Invalid credentials");
        await Expect(Page).Not.ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/admin/rooms"));
    }

    [Test]
    [Category("E2E")]
    public async Task AdminRooms_CreateAndDeleteRoom_UpdatesTheRoomList()
    {
        var rooms = await new AdminLoginPage(Page).LoginAsAdminAsync();
        var room = Room.Random();

        await rooms.CreateRoomAsync(room);
        try
        {
            var row = rooms.Room(room.Name);
            await Expect(row).ToBeVisibleAsync();
            await Expect(row).ToContainTextAsync(room.Type);
            await Expect(row).ToContainTextAsync(room.Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await Expect(row).ToContainTextAsync(string.Join(", ", room.Features));
        }
        finally
        {
            await rooms.DeleteRoomAsync(room.Name);
        }

        await Expect(rooms.Room(room.Name)).ToHaveCountAsync(0);
    }
}
