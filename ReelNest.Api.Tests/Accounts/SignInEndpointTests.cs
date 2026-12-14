using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R53, R55: signing in and out of <c>local</c> mode with the owner's e-mail and password.</summary>
public sealed class SignInEndpointTests
{
    private sealed record Me(Guid Id, string Name, bool Admin, string Mode);

    private sealed record Problem(string? Detail);

    private static Task<HttpResponseMessage> SignIn(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/Account/signin", new { email, password });

    [Fact]
    public async Task RightPassword_SetsTheSessionCookie_AndMeIsTheOwner()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient();

        var response = await SignIn(client, "Owner@Example.COM", TestApp.OwnerPassword);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("reelnest_session=", cookie); // INFRA-4 example 8
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.Equal(new Me(OwnerUser.Id, "Owner", true, "local"), await client.GetFromJsonAsync<Me>("/api/Account/me"));
    }

    // INFRA-4: the session cookie from before the rename is useless; signing in deletes it with its chunks.
    [Fact]
    public async Task SignIn_DeletesTheOldSessionCookie()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/Account/signin")
        {
            Headers = { { "Cookie", "udownload_session=chunks-2; udownload_sessionC1=a; udownload_sessionC2=b" } },
            Content = JsonContent.Create(new { email = TestApp.OwnerEmail, password = TestApp.OwnerPassword }),
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        foreach (var name in new[] { "udownload_session", "udownload_sessionC1", "udownload_sessionC2" })
            Assert.Contains(cookies, cookie => cookie.StartsWith(name + "=;") && cookie.Contains("expires=Thu, 01 Jan 1970"));
        Assert.Contains(cookies, cookie => cookie.StartsWith("reelnest_session="));
    }

    // INFRA-4 (R88): signing out deletes the old session cookie too.
    [Fact]
    public async Task SignOut_DeletesTheOldSessionCookie()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var signIn = await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);
        var session = signIn.Headers.GetValues("Set-Cookie").Single(cookie => cookie.StartsWith("reelnest_session=")).Split(';')[0];

        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/Account/signout")
        {
            Headers = { { "Cookie", $"{session}; udownload_session=chunks-2; udownload_sessionC1=a; udownload_sessionC2=b" } },
            Content = JsonContent.Create(new { }),
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();
        foreach (var name in new[] { "udownload_session", "udownload_sessionC1", "udownload_sessionC2", "reelnest_session" })
            Assert.Contains(cookies, cookie => cookie.StartsWith(name + "=;") && cookie.Contains("expires=Thu, 01 Jan 1970"));
    }

    // The dev frontend calls the API from another origin over https (as the profile cookie, USER-5).
    [Fact]
    public async Task OverHttps_TheSessionCookieMayCrossOrigins()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=none", cookie);
        Assert.Contains("httponly", cookie);
    }

    [Fact]
    public async Task WrongPasswordAndUnknownEmail_GetTheSame401_AndNoCookie()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient();

        var wrongPassword = await SignIn(client, TestApp.OwnerEmail, "not-the-password");
        var unknownEmail = await SignIn(client, "nobody@example.com", TestApp.OwnerPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
        Assert.False(wrongPassword.Headers.Contains("Set-Cookie"));
        Assert.False(unknownEmail.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Account/me")).StatusCode);
    }

    // Identity 8 reads the system clock for the lockout, so "5 minutes later" moves the lockout end into the past.
    [Fact]
    public async Task FiveFailures_LockTheAccount_UntilTheLockoutEnds()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient();
        for (var i = 0; i < 5; i++)
            await SignIn(client, TestApp.OwnerEmail, "not-the-password");

        var locked = await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);
        var lockoutEnd = await EndLockout(app);
        var later = await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.InRange(lockoutEnd - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
        Assert.Equal(HttpStatusCode.NoContent, later.StatusCode);
    }

    // R70: only the right password learns that the account is not enabled; a wrong one stays R53's 401.
    [Fact]
    public async Task ADisabledAccount_WithTheRightPassword_Gets403()
    {
        await using var app = TestApp.Local();
        using (var owner = await Family.Owner(app))
        {
            var cy = await Family.Create(owner, "Cy", "cy@example.com");
            await owner.PutAsJsonAsync($"/api/Users/{cy.Id}/enabled", new { enabled = false });
        }
        using var client = app.CreateClient();

        var right = await SignIn(client, "cy@example.com", Family.MemberPassword);
        var wrong = await SignIn(client, "cy@example.com", "not-the-password");

        Assert.Equal(HttpStatusCode.Forbidden, right.StatusCode);
        Assert.Equal("This account is not enabled. Ask an admin.", (await right.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.False(right.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Account/me")).StatusCode);
    }

    // R69: a waiting sign-up with the right password is told it waits; a wrong password stays R53's 401.
    [Fact]
    public async Task AWaitingSignUp_WithTheRightPassword_Gets403_SayingItWaits()
    {
        await using var app = SignUpEndpointTests.SignUpApp("approval");
        using var client = app.CreateClient();
        await SignUpEndpointTests.SignUp(client, "Eve", "eve@example.com", Family.MemberPassword);

        var right = await SignIn(client, "eve@example.com", Family.MemberPassword);
        var wrong = await SignIn(client, "eve@example.com", "not-the-password");

        Assert.Equal(HttpStatusCode.Forbidden, right.StatusCode);
        Assert.Equal("Your account is waiting for an admin's approval.", (await right.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.False(right.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Account/me")).StatusCode);
    }

    // A locked account says nothing more, even disabled and with the right password (R53, R70).
    [Fact]
    public async Task ALockedDisabledAccount_WithTheRightPassword_Gets401()
    {
        await using var app = SignUpEndpointTests.SignUpApp("approval");
        using var client = app.CreateClient();
        await SignUpEndpointTests.SignUp(client, "Eve", "eve@example.com", Family.MemberPassword);
        for (var i = 0; i < 5; i++)
            await SignIn(client, "eve@example.com", "not-the-password");

        var response = await SignIn(client, "eve@example.com", Family.MemberPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SignOut_RemovesTheCookie()
    {
        await using var app = TestApp.Local();
        using var client = app.CreateClient();
        await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);

        var response = await client.PostAsJsonAsync("/api/Account/signout", new { });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Account/me")).StatusCode);
    }

    [Fact]
    public async Task InNoneMode_SignInDoesNotExist()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var response = await SignIn(client, TestApp.OwnerEmail, TestApp.OwnerPassword);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>Moves the owner's lockout end into the past and returns where it was.</summary>
    private static async Task<DateTimeOffset> EndLockout(TestApp app)
    {
        using var scope = app.Services.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var owner = (await accounts.FindByEmailAsync(TestApp.OwnerEmail))!;
        var end = owner.LockoutEnd ?? DateTimeOffset.MinValue;
        await accounts.SetLockoutEndDateAsync(owner, DateTimeOffset.UtcNow.AddSeconds(-1));
        return end;
    }
}
