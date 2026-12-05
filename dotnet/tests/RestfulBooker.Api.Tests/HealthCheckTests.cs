using System.Net;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

[TestFixture]
[Category("Api")]
[Category("Smoke")]
public sealed class HealthCheckTests : ApiTestBase
{
    [Test]
    [Description("Documented: GET /ping answers 201 Created (unusual for a GET, but that is the contract).")]
    public async Task Ping_Returns201Created()
    {
        var response = await Api.PingAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Body.ShouldBe("Created");
    }
}
