using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

/// <summary>
/// Every write endpoint × every way of failing authentication: the answer must be 403
/// and the stored booking must not change (a rejected write must have no side effects).
/// </summary>
[TestFixture]
[Category("Api")]
public sealed class WriteAuthorizationTests : ApiTestBase
{
    public enum Write
    {
        Put,
        Patch,
        Delete,
    }

    private static readonly (string Name, RequestAuth Auth)[] BadAuths =
    [
        ("no auth", RequestAuth.None),
        ("invalid token", RequestAuth.Token("invalid-token")),
        ("empty token", RequestAuth.Token(string.Empty)),
        ("wrong basic password", RequestAuth.Basic("admin", "wrong")),
        ("basic without password", RequestAuth.RawHeader("Basic YWRtaW4=")),
        ("malformed basic", RequestAuth.RawHeader("Basic !!!not-base64")),
        ("bearer instead of cookie", RequestAuth.RawHeader("Bearer abc123")),
    ];

    private static IEnumerable<TestCaseData> Cases() =>
        from write in Enum.GetValues<Write>()
        from bad in BadAuths
        select new TestCaseData(write, bad.Auth).SetArgDisplayNames(write.ToString().ToUpperInvariant(), bad.Name);

    [TestCaseSource(nameof(Cases))]
    public async Task Write_WithBadAuth_Returns403_AndLeavesBookingUnchanged(Write write, RequestAuth auth)
    {
        var created = await CreateBookingAsync();

        var response = write switch
        {
            Write.Put => await Api.UpdateBookingAsync(created.Bookingid, BookingBuilder.Valid(), auth),
            Write.Patch => await Api.PartialUpdateBookingAsync(created.Bookingid, new { firstname = "Intruder" }, auth),
            Write.Delete => await Api.DeleteBookingAsync(created.Bookingid, auth),
            _ => throw new ArgumentOutOfRangeException(nameof(write)),
        };

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        response.Body.ShouldBe("Forbidden");
        await ShouldBeStoredAsync(created.Bookingid, created.Booking);
    }
}
