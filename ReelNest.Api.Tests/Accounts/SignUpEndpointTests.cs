using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R55, R68: signing up to <c>local</c> mode as <c>LOCAL_SIGNUP</c> allows.</summary>
public sealed class SignUpEndpointTests
{
    private sealed record SignUpSetting(string SignUp);

    private sealed record SignedUp(bool Enabled);

    private sealed record Problem(string? Detail);

    [Theory]
    [InlineData("off")]
    [InlineData("approval")]
    [InlineData("open")]
    public async Task TheSetting_IsReadWithoutASession(string setting)
    {
        await using var app = SignUpApp(setting);
        using var client = app.CreateClient();

        var answer = await client.GetFromJsonAsync<SignUpSetting>("/api/Account/signup");

        Assert.Equal(new SignUpSetting(setting), answer);
    }

    [Fact]
    public async Task InNoneMode_ThereIsNoSignUp()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var get = await client.GetAsync("/api/Account/signup");
        var post = await SignUp(client);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
    }

    [Fact]
    public async Task Off_Gets403_AndNothingIsCreated()
    {
        await using var app = SignUpApp("off");
        using var client = app.CreateClient();

        var response = await SignUp(client);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Sign-up is off", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.Equal(1, CountAccounts(app));
    }

    [Fact]
    public async Task Approval_CreatesADisabledMember_WithNoSession()
    {
        await using var app = SignUpApp("approval");
        using var client = app.CreateClient();

        var response = await SignUp(client);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new SignedUp(false), await response.Content.ReadFromJsonAsync<SignedUp>());
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Account/me")).StatusCode);
        using var owner = await Family.Owner(app);
        var eve = (await Family.List(owner)).Single(u => !u.Owner);
        Assert.Equal(("Eve", "Eve@example.com", "user", false), (eve.Name, eve.Email, eve.Role, eve.Enabled));
    }

    [Fact]
    public async Task Open_CreatesAnEnabledMember_AndSignsThemIn()
    {
        await using var app = SignUpApp("open");
        using var client = app.CreateClient();

        var response = await SignUp(client);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new SignedUp(true), await response.Content.ReadFromJsonAsync<SignedUp>());
        var me = await client.GetFromJsonAsync<Family.Me>("/api/Account/me");
        Assert.Equal(("Eve", false, "local"), (me!.Name, me.Admin, me.Mode));
        using var owner = await Family.Owner(app);
        var eve = (await Family.List(owner)).Single(u => !u.Owner);
        Assert.Equal((me.Id, "user", true), (eve.Id, eve.Role, eve.Enabled));
    }

    /// <summary>A <c>local</c>-mode API with <c>LOCAL_SIGNUP</c> set.</summary>
    internal static TestApp SignUpApp(string setting) =>
        TestApp.Local(configure: builder => builder.UseSetting("Auth:SignUp", setting));

    /// <summary>Eve signs up, asking to be admin (R68: never granted).</summary>
    internal static Task<HttpResponseMessage> SignUp(HttpClient client, string? name = " Eve ", string? email = "Eve@example.com",
        string? password = "12345678") =>
        client.PostAsJsonAsync("/api/Account/signup", new { name, email, password, role = "admin" });

    internal static int CountAccounts(TestApp app)
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Users.Count();
    }
}
