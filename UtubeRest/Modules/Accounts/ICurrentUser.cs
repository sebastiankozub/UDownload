using System.Security.Claims;

namespace UtubeRest.Accounts
{
    /// <summary>
    /// The current user: who a request is, read the same way in every auth mode (decision 003).
    /// Other modules filter their data by <see cref="UserId"/>.
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>Our user id (the <c>app_user_id</c> claim), never a login key.</summary>
        Guid UserId { get; }

        bool IsAdmin { get; }
    }

    /// <summary>Claim and role names shared by every auth mode.</summary>
    public static class AccountClaims
    {
        public const string UserId = "app_user_id";
        public const string AdminRole = "admin";
        public const string UserRole = "user";
    }

    /// <summary>Reads the current user from a signed-in principal, with no branch on the mode.</summary>
    internal sealed class CurrentUser(ClaimsPrincipal principal) : ICurrentUser
    {
        public Guid UserId => Guid.Parse(principal.FindFirstValue(AccountClaims.UserId)
            ?? throw new InvalidOperationException($"The signed-in user has no {AccountClaims.UserId} claim."));

        public bool IsAdmin => principal.IsInRole(AccountClaims.AdminRole);
    }
}
