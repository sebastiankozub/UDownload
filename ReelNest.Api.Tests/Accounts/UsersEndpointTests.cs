using System.Net;
using System.Net.Http.Json;
using ReelNest.Api.Accounts;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>R56, R57: an admin lists and creates users through <c>/api/Users</c>.</summary>
public sealed class UsersEndpointTests
{
    [Fact]
    public async Task AFreshDatabase_ListsOnlyTheOwner()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var users = await Family.List(owner);

        Assert.Equal([new Family.UserView(OwnerUser.Id, "Owner", TestApp.OwnerEmail, "admin", true, true)], users);
    }

    [Fact]
    public async Task Users_AreSortedByName()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Zoe", "zoe@example.com");
        await Family.Create(owner, "Ann", "ann@example.com");

        var users = await Family.List(owner);

        Assert.Equal(["Ann", "Owner", "Zoe"], users.Select(u => u.Name));
    }

    private sealed record ProfileView(Guid Id, string Name, bool Current);

    [Fact]
    public async Task ANewMember_SignsIn_AsThemselves_WithTheirOwnDefaultProfile()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ownerProfiles = await owner.GetFromJsonAsync<List<ProfileView>>("/api/Profiles");

        var response = await Family.Post(owner, " Ann ", "ann@example.com");
        var ann = await response.Content.ReadFromJsonAsync<Family.UserView>();
        using var annClient = await Family.SignedIn(app, "ann@example.com");
        var me = await annClient.GetFromJsonAsync<Family.Me>("/api/Account/me");
        var annProfiles = await annClient.GetFromJsonAsync<List<ProfileView>>("/api/Profiles");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new Family.UserView(ann!.Id, "Ann", "ann@example.com", "user", true, false), ann);
        Assert.NotEqual(OwnerUser.Id, ann.Id);
        Assert.Equal(new Family.Me(ann.Id, "Ann", false, "local"), me);
        var profile = Assert.Single(annProfiles!);
        Assert.Equal("Default", profile.Name);
        Assert.DoesNotContain(profile.Id, ownerProfiles!.Select(p => p.Id));
    }

    [Fact]
    public async Task ANewAdmin_IsAdmin()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Bob", "bob@example.com", role: "admin");
        using var bob = await Family.SignedIn(app, "bob@example.com");

        Assert.True((await bob.GetFromJsonAsync<Family.Me>("/api/Account/me"))!.Admin);
        Assert.Equal(2, (await Family.List(bob)).Count);
    }

    [Theory]
    [InlineData("enabled", "{\"enabled\":false}")]
    [InlineData("role", "{\"role\":\"admin\"}")]
    [InlineData("password", "{\"password\":\"new-password\"}")]
    public async Task AChangeToAnIdThatIsNotAUser_Gets404(string what, string body)
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);

        var response = await owner.PutAsync($"/api/Users/{Guid.NewGuid()}/{what}",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ARoleThatIsNotAdminOrUser_Gets400()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        var ann = await Family.Create(owner, "Ann", "ann@example.com");

        var response = await owner.PutAsJsonAsync($"/api/Users/{ann.Id}/role", new { role = "owner" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("user", (await Family.List(owner)).Single(u => u.Id == ann.Id).Role);
    }
}
