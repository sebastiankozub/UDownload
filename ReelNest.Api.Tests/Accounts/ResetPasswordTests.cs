using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R59: resetting a password ends the user's sessions and clears a lockout.</summary>
public sealed class ResetPasswordTests
{
    [Fact]
    public async Task Reset_EndsTheSession_ClearsTheLockout_AndOnlyTheNewPasswordWorks()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");
        using var annClient = await Family.SignedIn(app, "ann@example.com");
        using var attacker = app.CreateClient();
        for (var i = 0; i < 5; i++)
            await Family.SignIn(attacker, "ann@example.com", "not-the-password");

        var reset = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/password", new { password = "new-password" });
        var me = await annClient.GetAsync("/api/Account/me");
        using var fresh = app.CreateClient();
        var oldPassword = await Family.SignIn(fresh, "ann@example.com", Family.MemberPassword);
        var newPassword = await Family.SignIn(fresh, "ann@example.com", "new-password");

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, newPassword.StatusCode);
    }

    [Fact]
    public async Task AShortPassword_Gets400_AndTheOldOneStillWorks()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");

        var reset = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/password", new { password = "1234567" });

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        using var fresh = app.CreateClient();
        Assert.Equal(HttpStatusCode.NoContent, (await Family.SignIn(fresh, "ann@example.com", Family.MemberPassword)).StatusCode);
    }
}
