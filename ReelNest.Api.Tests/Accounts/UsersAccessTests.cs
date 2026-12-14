using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R56: <c>/api/Users</c> exists only in <c>local</c> mode and only for admins.</summary>
public sealed class UsersAccessTests
{
    private static readonly (string Method, string Url)[] Endpoints =
    [
        ("GET", "/api/Users"),
        ("POST", "/api/Users"),
        ("PUT", $"/api/Users/{Guid.NewGuid()}/enabled"),
        ("PUT", $"/api/Users/{Guid.NewGuid()}/role"),
        ("PUT", $"/api/Users/{Guid.NewGuid()}/password"),
    ];

    private static async Task<List<HttpStatusCode>> CallAll(HttpClient client)
    {
        var statuses = new List<HttpStatusCode>();
        foreach (var (method, url) in Endpoints)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
            statuses.Add((await client.SendAsync(request)).StatusCode);
        }
        return statuses;
    }

    [Fact]
    public async Task InNoneMode_TheUsersEndpointsDoNotExist()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        Assert.All(await CallAll(client), status => Assert.Equal(HttpStatusCode.NotFound, status));
    }

    [Fact]
    public async Task WithoutASession_Get401()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.All(await CallAll(client), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
    }

    [Fact]
    public async Task AMember_Gets403()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");
        using var ann = await Family.SignedIn(app, "ann@example.com");

        Assert.All(await CallAll(ann), status => Assert.Equal(HttpStatusCode.Forbidden, status));
    }
}
