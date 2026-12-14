using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// The <c>none</c> scheme: every request is the Owner, an admin, with no sign-in, cookie or user row (decision 003).
    /// Registered only in <c>none</c> mode.
    /// </summary>
    internal sealed class NoneAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Scheme = "none";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity(
                [
                    new Claim(AccountClaims.UserId, OwnerUser.Id.ToString()),
                    new Claim(ClaimTypes.Name, OwnerUser.Name),
                    new Claim(ClaimTypes.Role, AccountClaims.AdminRole),
                ],
                Scheme);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
