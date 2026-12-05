using System.Globalization;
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

        try
        {
            await rooms.CreateRoomAsync(room);

            await Expect(rooms.Room(room.Name)).ToHaveCountAsync(1);
            await Expect(rooms.TypeCell(room.Name)).ToHaveTextAsync(room.Type);
            await Expect(rooms.AccessibleCell(room.Name)).ToHaveTextAsync(room.Accessible ? "true" : "false");
            await Expect(rooms.PriceCell(room.Name)).ToHaveTextAsync(room.Price.ToString(CultureInfo.InvariantCulture));
            await Expect(rooms.DetailsCell(room.Name)).ToHaveTextAsync(string.Join(", ", room.Features));

            await rooms.DeleteRoomAsync(room.Name);

            await Expect(rooms.Room(room.Name)).ToHaveCountAsync(0);
        }
        finally
        {
            await rooms.TryDeleteRoomAsync(room.Name);
        }
    }
}
