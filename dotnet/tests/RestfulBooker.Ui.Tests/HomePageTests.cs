using RestfulBooker.Ui.Tests.Infrastructure;
using RestfulBooker.Ui.Tests.Pages;

namespace RestfulBooker.Ui.Tests;

[TestFixture]
public sealed class HomePageTests : UiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task HomePage_ShowsTheBedAndBreakfastWithBookableRooms()
    {
        var home = await new HomePage(Page).OpenAsync();

        await Expect(Page).ToHaveTitleAsync("Restful-booker-platform demo");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Welcome to Shady Meadows B&B" })).ToBeVisibleAsync();
        await Expect(home.RoomCards.First).ToBeVisibleAsync();
        await Expect(home.RoomCards.First.GetByRole(AriaRole.Link, new() { Name = "Book now" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task HomePage_AdminLink_OpensTheLoginPage()
    {
        await new HomePage(Page).OpenAsync();

        await Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Admin" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/admin$"));
        await Expect(Page.Locator("#doLogin")).ToBeVisibleAsync();
    }
}
