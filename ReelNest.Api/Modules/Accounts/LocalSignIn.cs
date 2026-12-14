using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ReelNest.Api.Host;

namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// Signing in to <c>local</c> mode (R53): an account found by e-mail and its password give the session cookie,
    /// which carries our user's id (<c>app_user_id</c>) and role, read from the account's login (decision 003).
    /// </summary>
    internal sealed class LocalSignIn(UserManager<IdentityUser<Guid>> accounts, AccountsDbContext db)
    {
        public const string Scheme = "local";

        /// <summary>
        /// The session's user; refused for an unknown e-mail, a wrong password or a locked account (one answer for all, R53);
        /// not enabled for a disabled user with the right password (R70), waiting for a waiting sign-up (R69).
        /// </summary>
        public async Task<SignInCheck> Check(string email, string password)
        {
            var account = await accounts.FindByEmailAsync(email.Trim());
            if (account is null || await accounts.IsLockedOutAsync(account))
                return SignInCheck.Refused;
            if (!await accounts.CheckPasswordAsync(account, password))
            {
                await accounts.AccessFailedAsync(account);
                return SignInCheck.Refused;
            }
            await accounts.ResetAccessFailedCountAsync(account);

            var user = await db.Logins
                .Where(login => login.Provider == Login.Local && login.Key == account.Id.ToString())
                .Join(db.AppUsers, login => login.UserId, user => user.Id, (_, user) => user)
                .SingleOrDefaultAsync();
            if (user is null)
                return SignInCheck.Refused;
            // Only someone who knows the password learns that the account is disabled (R70).
            if (!user.Enabled)
                return user.Waiting ? SignInCheck.WaitingSignUp : SignInCheck.NotEnabled;

            return new SignInCheck(Principal(user, account.SecurityStamp));
        }

        /// <summary>The session's claims: our user's id, name and role, and the account's security stamp (R58, R59).</summary>
        internal static ClaimsPrincipal Principal(AppUser user, string? securityStamp) =>
            new(new ClaimsIdentity(
                [
                    new Claim(AccountClaims.UserId, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim(SessionCheck.SecurityStamp, securityStamp ?? ""),
                ],
                Scheme));
    }

    /// <summary>
    /// What a sign-in check found: the session's user, or none, telling a disabled account (R70) and a waiting sign-up (R69) apart.
    /// </summary>
    internal sealed record SignInCheck(ClaimsPrincipal? User, bool Disabled = false, bool Waiting = false)
    {
        public static readonly SignInCheck Refused = new((ClaimsPrincipal?)null);

        public static readonly SignInCheck NotEnabled = new(null, Disabled: true);

        public static readonly SignInCheck WaitingSignUp = new(null, Disabled: true, Waiting: true);
    }

    /// <summary>
    /// Checks the session cookie on every request against the stored user (R58-R60): a user gone or disabled, or an
    /// account whose security stamp changed since sign-in (password reset, disable), ends the session with 401;
    /// otherwise the stored role replaces the one in the cookie.
    /// </summary>
    internal static class SessionCheck
    {
        public const string SecurityStamp = "security_stamp";

        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            var principal = context.Principal!;
            var db = context.HttpContext.RequestServices.GetRequiredService<AccountsDbContext>();
            var user = Guid.TryParse(principal.FindFirstValue(AccountClaims.UserId), out var userId)
                ? await db.AppUsers.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId)
                : null;
            var key = user is null ? null : await db.Logins
                .Where(l => l.UserId == userId && l.Provider == Login.Local)
                .Select(l => l.Key)
                .SingleOrDefaultAsync();
            var stamp = Guid.TryParse(key, out var accountId)
                ? await db.Users.Where(a => a.Id == accountId).Select(a => a.SecurityStamp).SingleOrDefaultAsync()
                : null;

            if (user is null || !user.Enabled || stamp is null || stamp != principal.FindFirstValue(SecurityStamp))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(LocalSignIn.Scheme);
                return;
            }
            if (!principal.IsInRole(user.Role) || principal.Identity?.Name != user.Name)
            {
                context.ReplacePrincipal(LocalSignIn.Principal(user, stamp));
                context.ShouldRenew = true;
            }
        }
    }

    /// <summary>The session cookie travels as <see cref="BrowserCookie"/> says, like the profile cookie.</summary>
    internal sealed class SessionCookieManager : ICookieManager
    {
        public const string Name = "reelnest_session";

        /// <summary>The session cookie's name before the app was called ReelNest: never read, deleted whenever the session cookie is written or deleted.</summary>
        public const string OldName = "udownload_session";

        private readonly ChunkingCookieManager _inner = new();

        public string? GetRequestCookie(HttpContext context, string key) => _inner.GetRequestCookie(context, key);

        public void AppendResponseCookie(HttpContext context, string key, string? value, CookieOptions options)
        {
            DeleteOldCookie(context);
            _inner.AppendResponseCookie(context, key, value, BrowserCookie.Apply(options, context.Request));
        }

        public void DeleteCookie(HttpContext context, string key, CookieOptions options)
        {
            DeleteOldCookie(context);
            _inner.DeleteCookie(context, key, BrowserCookie.Apply(options, context.Request));
        }

        private void DeleteOldCookie(HttpContext context)
        {
            if (context.Request.Cookies.ContainsKey(OldName))
                _inner.DeleteCookie(context, OldName, BrowserCookie.Apply(new CookieOptions(), context.Request));
        }
    }
}
