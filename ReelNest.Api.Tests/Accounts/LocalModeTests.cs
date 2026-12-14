using System.Net;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R41, R54, R55: in <c>local</c> mode only the session cookie signs a request in; without it every endpoint answers 401.</summary>
public sealed class LocalModeTests
{
    [Theory]
    [InlineData("/api/Account/me")]
    [InlineData("/api/Profiles")]
    [InlineData("/api/StreamStorage/files")]
    public async Task NoCookie_Gets401NotARedirect(string url)
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TheNoneScheme_IsNotRegistered()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient();

        var schemes = await app.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync();

        Assert.DoesNotContain(schemes, scheme => scheme.Name == "none");
    }

    // Risk "an endpoint is left open" (decision 003): every mapped endpoint, with made-up route values, refuses a request
    // without a session; sign-in, sign-out and sign-up (with its setting) are the only ones open (R55). Refused before any action runs, so no yt-dlp.
    [Fact]
    public async Task EveryEndpointButSignInOutAndUp_Gets401WithoutACookie()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => (Method: method, Url: "/" + Url(endpoint.RoutePattern.RawText!))))
            .ToList();
        (string Method, string Url)[] openOnes =
        [
            ("POST", "/api/Account/signin"), ("POST", "/api/Account/signout"),
            ("GET", "/api/Account/signup"), ("POST", "/api/Account/signup"),
        ];
        Assert.All(openOnes, e => Assert.Contains(e, endpoints));
        endpoints.RemoveAll(e => openOnes.Contains(e));
        Assert.True(endpoints.Count > 10, $"only {endpoints.Count} endpoints found");

        var open = new List<string>();
        foreach (var (method, url) in endpoints)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
            var response = await client.SendAsync(request);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                open.Add($"{method} {url}: {(int)response.StatusCode}");
        }

        Assert.Empty(open);
    }

    /// <summary>The route with every parameter replaced by a made-up value.</summary>
    private static string Url(string pattern) =>
        System.Text.RegularExpressions.Regex.Replace(pattern.TrimStart('/'), @"\{[^}]+\}", "x");
}
