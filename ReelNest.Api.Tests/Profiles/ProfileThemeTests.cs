using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>A profile's theme, <c>PUT /api/Profiles/{id}/theme</c> (R80, R81), in <c>none</c> mode as the Owner unless a test says otherwise.</summary>
public sealed class ProfileThemeTests
{
    private sealed record ProfileView(Guid Id, string Name, bool Current, string? ThemeId);

    private static async Task<List<ProfileView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles"))!;

    private static async Task<ProfileView> Add(HttpClient client, string name) =>
        (await (await client.PostAsJsonAsync("/api/Profiles", new { name })).Content.ReadFromJsonAsync<ProfileView>())!;

    private static Task<HttpResponseMessage> SetTheme(HttpClient client, Guid id, string? themeId) =>
        client.PutAsJsonAsync($"/api/Profiles/{id}/theme", new { themeId });

    private static async Task<string?> ThemeOf(HttpClient client, Guid id) =>
        Assert.Single(await List(client), profile => profile.Id == id).ThemeId;

    [Fact]
    public async Task AProfile_StartsWithoutATheme()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var first = Assert.Single(await List(client));

        Assert.Null(first.ThemeId);
    }

    [Fact]
    public async Task SettingATheme_KeepsItOnThatProfile()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        var kids = await Add(client, "Kids");

        var answer = await SetTheme(client, kids.Id, "rose");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var view = await answer.Content.ReadFromJsonAsync<ProfileView>();
        Assert.Equal(kids.Id, view!.Id);
        Assert.Equal("rose", view.ThemeId);
        Assert.Equal("rose", await ThemeOf(client, kids.Id));
        Assert.Null(await ThemeOf(client, home.Id));
    }

    [Fact]
    public async Task ClearingTheTheme_FollowsTheDefault()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var kids = await Add(client, "Kids");
        await SetTheme(client, kids.Id, "rose");

        var answer = await SetTheme(client, kids.Id, null);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Null((await answer.Content.ReadFromJsonAsync<ProfileView>())!.ThemeId);
        Assert.Null(await ThemeOf(client, kids.Id));
    }

    [Fact]
    public async Task SettingATheme_FollowsTheRules()
    {
        await using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var kids = await Add(owner, "Kids");
        await SetTheme(owner, kids.Id, "rose");
        await owner.PutAsJsonAsync("/api/Themes/violet/enabled", new { enabled = false });

        var unknownTheme = await SetTheme(owner, kids.Id, "nope");
        var disabledTheme = await SetTheme(owner, kids.Id, "violet");
        var unknownProfile = await SetTheme(owner, Guid.NewGuid(), "green");
        var othersProfile = await SetTheme(other, kids.Id, "green");

        Assert.Equal(HttpStatusCode.BadRequest, unknownTheme.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, disabledTheme.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownProfile.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, othersProfile.StatusCode);
        Assert.Equal("rose", await ThemeOf(owner, kids.Id));
    }
}
