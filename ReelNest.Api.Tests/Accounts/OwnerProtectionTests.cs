using System.Net;
using System.Net.Http.Json;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R61: the owner cannot be disabled, lose admin or get a password from the app, so there is always an admin.</summary>
public sealed class OwnerProtectionTests
{
    [Fact]
    public async Task AnotherAdmin_CannotDisableDemoteOrResetTheOwner()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Bob", "bob@example.com", role: "admin");
        using var bob = await Family.SignedIn(app, "bob@example.com");

        var disable = await bob.PutAsJsonAsync($"/api/Users/{OwnerUser.Id}/enabled", new { enabled = false });
        var demote = await bob.PutAsJsonAsync($"/api/Users/{OwnerUser.Id}/role", new { role = "user" });
        var password = await bob.PutAsJsonAsync($"/api/Users/{OwnerUser.Id}/password", new { password = "bobs-password" });

        Assert.Equal(HttpStatusCode.Conflict, disable.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, demote.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, password.StatusCode);
        using var again = await Family.Owner(app);
        Assert.True((await again.GetFromJsonAsync<Family.Me>("/api/Account/me"))!.Admin);
        Assert.Equal(new Family.UserView(OwnerUser.Id, "Owner", TestApp.OwnerEmail, "admin", true, true),
            (await Family.List(owner)).Single(u => u.Owner));
    }

    [Fact]
    public async Task TheOwner_CannotDisableThemselves()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var disable = await owner.PutAsJsonAsync($"/api/Users/{OwnerUser.Id}/enabled", new { enabled = false });

        Assert.Equal(HttpStatusCode.Conflict, disable.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/Account/me")).StatusCode);
    }

    // Already admin: nothing to refuse.
    [Fact]
    public async Task MakingTheOwnerAdmin_ChangesNothing()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var response = await owner.PutAsJsonAsync($"/api/Users/{OwnerUser.Id}/role", new { role = "admin" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
