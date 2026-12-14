using System.Net;
using System.Net.Http.Json;
using static ReelNest.Api.Tests.Accounts.SignUpEndpointTests;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R69: a sign-up under <c>approval</c> waits for an admin; enabling ends waiting, disabling never starts it.</summary>
public sealed class SignUpApprovalTests
{
    [Fact]
    public async Task ASignUpUnderApproval_IsWaiting_AndNotEnabled()
    {
        await using var app = SignUpApp("approval");
        using var client = app.CreateClient();
        await SignUp(client);

        var eve = await Eve(app);

        Assert.Equal((false, true), (eve.Enabled, eve.Waiting));
    }

    [Fact]
    public async Task AnOpenSignUp_AndAnAdminsCreate_AreNotWaiting()
    {
        await using var app = SignUpApp("open");
        using var client = app.CreateClient();
        await SignUp(client);
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ada", "ada@example.com");

        var users = await Family.List(owner);

        Assert.All(users, user => Assert.False(user.Waiting));
    }

    [Fact]
    public async Task Enabling_EndsWaiting_AndTheUserSignsIn()
    {
        await using var app = SignUpApp("approval");
        using var client = app.CreateClient();
        await SignUp(client, password: Family.MemberPassword);
        using var owner = await Family.Owner(app);

        var enabled = await owner.PutAsJsonAsync($"/api/Users/{(await Eve(app)).Id}/enabled", new { enabled = true });
        var eve = await Eve(app);

        Assert.Equal(HttpStatusCode.NoContent, enabled.StatusCode);
        Assert.Equal((true, false), (eve.Enabled, eve.Waiting));
        using var signedIn = await Family.SignedIn(app, "Eve@example.com");
    }

    [Fact]
    public async Task Disabling_AnApprovedSignUp_NeverStartsWaiting()
    {
        await using var app = SignUpApp("approval");
        using var client = app.CreateClient();
        await SignUp(client);
        using var owner = await Family.Owner(app);
        var id = (await Eve(app)).Id;
        await owner.PutAsJsonAsync($"/api/Users/{id}/enabled", new { enabled = true });

        await owner.PutAsJsonAsync($"/api/Users/{id}/enabled", new { enabled = false });
        var eve = await Eve(app);

        Assert.Equal((false, false), (eve.Enabled, eve.Waiting));
    }

    private static async Task<Family.UserView> Eve(TestApp app)
    {
        using var owner = await Family.Owner(app);
        return (await Family.List(owner)).Single(u => u.Name == "Eve");
    }
}
