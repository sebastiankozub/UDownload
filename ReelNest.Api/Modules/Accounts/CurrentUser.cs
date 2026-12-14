using System.Security.Claims;
using ReelNest.Api.Accounts.Contracts;

namespace ReelNest.Api.Accounts
{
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
