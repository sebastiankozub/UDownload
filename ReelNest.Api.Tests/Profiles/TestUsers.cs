using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>
/// A test app where a request is signed in as the user in the <c>X-Test-User</c> header (a member),
/// as the Owner without it (an admin, as in <c>none</c> mode).
/// </summary>
internal static class TestUsers
{
    public const string Header = "X-Test-User";

    private const string SchemeName = "test-user";

    public static TestApp App() => new(builder => builder.ConfigureTestServices(services =>
        services.AddAuthentication(SchemeName).AddScheme<AuthenticationSchemeOptions, Handler>(SchemeName, null)));

    private sealed class Handler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = Request.Headers.TryGetValue(Header, out var value)
                ? [new Claim(AccountClaims.UserId, value.ToString())]
                : new[] { new Claim(AccountClaims.UserId, OwnerUser.Id.ToString()), new Claim(ClaimTypes.Role, AccountClaims.AdminRole) };
            var identity = new ClaimsIdentity(claims, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
        }
    }
}
