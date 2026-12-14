using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R60: a role change applies from the user's next request, on the same session.</summary>
public sealed class UserRoleTests
{
    [Fact]
    public async Task ARoleChange_AppliesOnTheSameSession()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");
        using var annClient = await Family.SignedIn(app, "ann@example.com");

        var promoted = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/role", new { role = "admin" });
        var asAdmin = await annClient.GetAsync("/api/Users");
        var me = await annClient.GetFromJsonAsync<Family.Me>("/api/Account/me");
        var demoted = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/role", new { role = "user" });
        var asMember = await annClient.GetAsync("/api/Users");

        Assert.Equal(HttpStatusCode.NoContent, promoted.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
        Assert.True(me!.Admin);
        Assert.Equal(HttpStatusCode.NoContent, demoted.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asMember.StatusCode);
        Assert.Equal("user", (await Family.List(owner)).Single(u => u.Id == ann.Id).Role);
    }
}
