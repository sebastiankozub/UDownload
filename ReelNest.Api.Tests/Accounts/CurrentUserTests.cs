using System.Security.Claims;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

public sealed class CurrentUserTests
{
    private static readonly Guid X = Guid.Parse("6f1c1f9e-3c1a-4d8e-9d6b-2f1e0c7a5b31");

    private static ClaimsPrincipal SignedIn(params Claim[] claims) => new(new ClaimsIdentity(claims, "Test"));

    [Fact]
    public void Admin_IsReadFromTheClaims()
    {
        var user = new CurrentUser(SignedIn(
            new Claim(AccountClaims.UserId, X.ToString()),
            new Claim(ClaimTypes.Role, AccountClaims.AdminRole)));

        Assert.Equal(X, user.UserId);
        Assert.True(user.IsAdmin);
    }

    [Fact]
    public void User_IsNotAdmin()
    {
        var user = new CurrentUser(SignedIn(
            new Claim(AccountClaims.UserId, X.ToString()),
            new Claim(ClaimTypes.Role, "user")));

        Assert.Equal(X, user.UserId);
        Assert.False(user.IsAdmin);
    }
}
