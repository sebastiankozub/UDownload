using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>A profile's download defaults, <c>PUT /api/Profiles/{id}/defaults</c> (R83), in <c>none</c> mode as the Owner unless a test says otherwise.</summary>
public sealed class ProfileDefaultsTests
{
    private sealed record Defaults(string? DownloadKind, int? MaxHeight, string? Container);

    private sealed record ProfileView(Guid Id, string Name, bool Current, string? ThemeId, Defaults? Defaults);

    private static async Task<List<ProfileView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles"))!;

    [Fact]
    public async Task ANewProfile_HasNoDefaults()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var first = Assert.Single(await List(client));

        Assert.Equal(new Defaults(null, null, null), first.Defaults);
    }

    [Fact]
    public async Task Defaults_AreStoredAndCleared()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        var wanted = new Defaults("merge", 720, "mp4");

        var stored = await SetDefaults(client, home.Id, wanted);

        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        Assert.Equal(wanted, (await stored.Content.ReadFromJsonAsync<ProfileView>())!.Defaults);
        Assert.Equal(wanted, await DefaultsOf(client, home.Id));

        var cleared = await SetDefaults(client, home.Id, new Defaults(null, null, null));

        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Equal(new Defaults(null, null, null), await DefaultsOf(client, home.Id));
    }

    [Theory]
    [InlineData("both", 720, "mp4", "kind")]
    [InlineData("merge", 700, "mp4", "height")]
    [InlineData("merge", 720, "avi", "container")]
    public async Task UnknownValues_AreRefused(string kind, int height, string container, string named)
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        var stored = new Defaults("audio", 480, "webm");
        await SetDefaults(client, home.Id, stored);

        var answer = await SetDefaults(client, home.Id, new Defaults(kind, height, container));

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains(named, await answer.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(stored, await DefaultsOf(client, home.Id));
    }

    [Fact]
    public async Task AnotherUsersProfile_IsNotFound()
    {
        await using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var home = Assert.Single(await List(owner));

        var othersProfile = await SetDefaults(other, home.Id, new Defaults("audio", null, null));
        var unknownProfile = await SetDefaults(owner, Guid.NewGuid(), new Defaults("audio", null, null));

        Assert.Equal(HttpStatusCode.NotFound, othersProfile.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownProfile.StatusCode);
        Assert.Equal(new Defaults(null, null, null), await DefaultsOf(owner, home.Id));
    }

    private static Task<HttpResponseMessage> SetDefaults(HttpClient client, Guid id, Defaults defaults) =>
        client.PutAsJsonAsync($"/api/Profiles/{id}/defaults", defaults);

    private static async Task<Defaults?> DefaultsOf(HttpClient client, Guid id) =>
        Assert.Single(await List(client), profile => profile.Id == id).Defaults;
}
