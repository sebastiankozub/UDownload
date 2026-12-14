using System.Net;

namespace ReelNest.Api.Tests.Host;

/// <summary>USER-5: the browser may send the profile cookie only from an allowed front origin.</summary>
public sealed class CorsCredentialsTests
{
    private const string Allowed = "http://localhost:64100";

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.Single() : null;

    [Fact]
    public async Task AnAllowedOrigin_MaySendCredentials()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();

        var answer = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/Account/me") { Headers = { { "Origin", Allowed } } });

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(Allowed, Header(answer, "Access-Control-Allow-Origin"));
        Assert.Equal("true", Header(answer, "Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task APreflightFromAnAllowedOrigin_AllowsCredentialsAndPut()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/Profiles/current")
        {
            Headers =
            {
                { "Origin", Allowed },
                { "Access-Control-Request-Method", "PUT" },
                { "Access-Control-Request-Headers", "content-type" },
            },
        };

        var answer = await client.SendAsync(preflight);

        Assert.Equal(Allowed, Header(answer, "Access-Control-Allow-Origin"));
        Assert.Equal("true", Header(answer, "Access-Control-Allow-Credentials"));
        Assert.Contains("PUT", Header(answer, "Access-Control-Allow-Methods"));
    }

    [Fact]
    public async Task AnotherOrigin_GetsNoCorsHeaders()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();

        var answer = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, "/api/Account/me") { Headers = { { "Origin", "http://evil.example" } } });

        Assert.Null(Header(answer, "Access-Control-Allow-Origin"));
        Assert.Null(Header(answer, "Access-Control-Allow-Credentials"));
    }
}
