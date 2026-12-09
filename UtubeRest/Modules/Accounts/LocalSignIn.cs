using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UtubeRest.Host;

namespace UtubeRest.Accounts
{
    /// <summary>
    /// Signing in to <c>local</c> mode (R53): an account found by e-mail and its password give the session cookie,
    /// which carries our user's id (<c>app_user_id</c>) and role, read from the account's login (decision 003).
    /// </summary>
    internal sealed class LocalSignIn(UserManager<IdentityUser<Guid>> accounts, AccountsDbContext db)
    {
        public const string Scheme = "local";

        /// <summary>The session's user, or null for an unknown e-mail, a wrong password or a locked account (one answer for all).</summary>
        public async Task<ClaimsPrincipal?> Check(string email, string password)
        {
            var account = await accounts.FindByEmailAsync(email.Trim());
            if (account is null || await accounts.IsLockedOutAsync(account))
                return null;
            if (!await accounts.CheckPasswordAsync(account, password))
            {
                await accounts.AccessFailedAsync(account);
                return null;
            }
            await accounts.ResetAccessFailedCountAsync(account);

            var user = await db.Logins
                .Where(login => login.Provider == Login.Local && login.Key == account.Id.ToString())
                .Join(db.AppUsers, login => login.UserId, user => user.Id, (_, user) => user)
                .SingleOrDefaultAsync();
            if (user is null)
                return null;

            return new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(AccountClaims.UserId, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Role, user.Role),
                ],
                Scheme));
        }
    }

    /// <summary>The session cookie travels as <see cref="BrowserCookie"/> says, like the profile cookie.</summary>
    internal sealed class SessionCookieManager : ICookieManager
    {
        public const string Name = "udownload_session";

        private readonly ChunkingCookieManager _inner = new();

        public string? GetRequestCookie(HttpContext context, string key) => _inner.GetRequestCookie(context, key);

        public void AppendResponseCookie(HttpContext context, string key, string? value, CookieOptions options) =>
            _inner.AppendResponseCookie(context, key, value, BrowserCookie.Apply(options, context.Request));

        public void DeleteCookie(HttpContext context, string key, CookieOptions options) =>
            _inner.DeleteCookie(context, key, BrowserCookie.Apply(options, context.Request));
    }
}
