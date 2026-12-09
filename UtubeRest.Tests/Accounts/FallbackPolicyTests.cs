using System.Net;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace UtubeRest.Tests.Accounts;

/// <summary>R41: every endpoint requires a signed-in user; without one the answer is 401, never a redirect.</summary>
public sealed class FallbackPolicyTests
{
    /// <summary>A scheme that signs in nobody, standing in for a mode where the request has no session.</summary>
    private sealed class NobodyHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Scheme = "nobody";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());
    }

    // The playlist id is refused before yt-dlp runs (R15), so even an open endpoint never calls YouTube here.
    [Theory]
    [InlineData("/api/StreamStorage/files")]
    [InlineData("/api/Search/playlist/stream?id=not%20an%20id")]
    [InlineData("/api/Account/me")]
    public async Task Anonymous_Gets401NotARedirect(string url)
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddAuthentication(NobodyHandler.Scheme)
                    .AddScheme<AuthenticationSchemeOptions, NobodyHandler>(NobodyHandler.Scheme, null)));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }
}
