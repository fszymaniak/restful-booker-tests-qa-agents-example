using RestfulBooker.Ui.Tests.Infrastructure;
using RestfulBooker.Ui.Tests.Pages;

namespace RestfulBooker.Ui.Tests;

[TestFixture]
public sealed class ContactFormTests : UiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task ContactForm_WithValidData_ThanksTheSenderByName()
    {
        var home = await new HomePage(Page).OpenAsync();
        var message = ContactMessage.Random();

        await home.SendMessageAsync(message);

        await Expect(home.ContactSection).ToContainTextAsync($"Thanks for getting in touch {message.Name}!");
        await Expect(home.ContactSection).ToContainTextAsync(message.Subject);
    }

    [Test]
    public async Task ContactForm_Empty_ShowsAllValidationErrors()
    {
        var home = await new HomePage(Page).OpenAsync();

        await home.SubmitContactFormAsync();

        string[] expected =
        [
            "Name may not be blank",
            "Email may not be blank",
            "Phone may not be blank",
            "Subject may not be blank",
            "Message may not be blank",
            "Phone must be between 11 and 21 characters.",
            "Subject must be between 5 and 100 characters.",
            "Message must be between 20 and 2000 characters.",
        ];
        foreach (var error in expected)
        {
            await Expect(home.ContactAlerts).ToContainTextAsync(error);
        }
    }

    [Test]
    public async Task ContactForm_WithTooShortMessage_ShowsLengthError()
    {
        var home = await new HomePage(Page).OpenAsync();

        await home.SendMessageAsync(ContactMessage.Random() with { Body = "Too short" });

        await Expect(home.ContactAlerts).ToContainTextAsync("Message must be between 20 and 2000 characters.");
        await Expect(home.ContactSection).Not.ToContainTextAsync("Thanks for getting in touch");
    }

    [Test]
    [Category("E2E")]
    public async Task ContactForm_SentMessage_AppearsInAdminInbox()
    {
        var home = await new HomePage(Page).OpenAsync();
        var message = ContactMessage.Random();
        await home.SendMessageAsync(message);
        await Expect(home.ContactSection).ToContainTextAsync("Thanks for getting in touch");

        await new AdminLoginPage(Page).LoginAsAdminAsync();
        var inbox = await new AdminMessagesPage(Page).OpenAsync();

        await Expect(inbox.MessageFrom(message.Name)).ToContainTextAsync(message.Subject);

        // Leave the shared inbox as we found it.
        await inbox.DeleteMessageFromAsync(message.Name);
        await Expect(inbox.MessageFrom(message.Name)).ToHaveCountAsync(0);
    }
}
