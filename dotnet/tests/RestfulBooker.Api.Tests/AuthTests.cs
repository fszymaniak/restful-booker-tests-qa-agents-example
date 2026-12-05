using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
public sealed class AuthTests : ApiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task CreateToken_WithValidCredentials_ReturnsToken()
    {
        var response = await Api.CreateTokenAsync(Admin);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = response.As<AuthResponse>();
        body.Token.ShouldNotBeNullOrWhiteSpace();
        body.Reason.ShouldBeNull();
    }

    [Test]
    public async Task CreateToken_TwiceInARow_ReturnsDifferentTokens()
    {
        var first = await Api.GetTokenAsync(Admin);
        var second = await Api.GetTokenAsync(Admin);

        second.ShouldNotBe(first);
    }

    [Test]
    public async Task Token_FromCreateToken_AuthorizesAWrite()
    {
        var booking = await CreateBookingAsync();
        var token = await Api.GetTokenAsync(Admin);

        var response = await Api.PartialUpdateBookingAsync(booking.Bookingid, new { firstname = "Tokenized" }, RequestAuth.Token(token));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [TestCase("admin", "wrong-password", TestName = "CreateToken_WithWrongPassword_Returns200WithReason_InsteadOf401")]
    [TestCase("nobody", "password123", TestName = "CreateToken_WithUnknownUser_Returns200WithReason_InsteadOf401")]
    [TestCase("", "", TestName = "CreateToken_WithEmptyCredentials_Returns200WithReason_InsteadOf401")]
    [KnownBug(Issues.BadCredentialsReturn200)]
    public async Task CreateToken_WithBadCredentials(string username, string password)
    {
        var response = await Api.CreateTokenAsync(new Credentials(username, password));

        // Expected: 401 Unauthorized. Actual: 200 OK with a "reason" field.
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = response.As<AuthResponse>();
        body.Token.ShouldBeNull();
        body.Reason.ShouldBe("Bad credentials");
    }
}
