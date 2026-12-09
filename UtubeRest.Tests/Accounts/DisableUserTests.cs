using System.Net;
using System.Net.Http.Json;

namespace UtubeRest.Tests.Accounts;

/// <summary>R58: a disabled user cannot sign in and their sessions end at their next request.</summary>
public sealed class DisableUserTests
{
    [Fact]
    public async Task Disabling_EndsTheSession_AndRefusesSignIn_LikeAWrongPassword_UntilEnabled()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");
        using var annClient = await Family.SignedIn(app, "ann@example.com");

        var disabled = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/enabled", new { enabled = false });
        var me = await annClient.GetAsync("/api/Account/me");
        using var fresh = app.CreateClient();
        var signIn = await Family.SignIn(fresh, "ann@example.com", Family.MemberPassword);
        var wrongPassword = await Family.SignIn(fresh, TestApp.OwnerEmail, "not-the-password");
        var listed = (await Family.List(owner)).Single(u => u.Id == ann.Id);
        var enabled = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/enabled", new { enabled = true });
        var signInAgain = await Family.SignIn(fresh, "ann@example.com", Family.MemberPassword);

        Assert.Equal(HttpStatusCode.NoContent, disabled.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await signIn.Content.ReadAsStringAsync());
        Assert.False(listed.Enabled);
        Assert.Equal(HttpStatusCode.NoContent, enabled.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, signInAgain.StatusCode);
    }

    // A session from before the disable stays ended after enabling: the cookie it had is not good again.
    [Fact]
    public async Task Enabling_DoesNotRevive_ASessionFromBefore()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");
        using var annClient = await Family.SignedIn(app, "ann@example.com");
        var cookie = await SessionCookie(app, "ann@example.com");

        await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/enabled", new { enabled = false });
        await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/enabled", new { enabled = true });
        using var old = app.CreateClient();
        old.DefaultRequestHeaders.Add("Cookie", cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, (await old.GetAsync("/api/Account/me")).StatusCode);
    }

    [Fact]
    public async Task AMissingEnabled_Gets400()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");

        var response = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/enabled", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>Signs in on a client that keeps no cookies and returns the session cookie as a request header value.</summary>
    internal static async Task<string> SessionCookie(TestApp app, string email, string password = Family.MemberPassword)
    {
        using var client = app.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { HandleCookies = false });
        var response = await Family.SignIn(client, email, password);
        return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }
}
