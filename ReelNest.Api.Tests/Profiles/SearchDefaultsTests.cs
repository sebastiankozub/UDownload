using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>A profile's search defaults, <c>PUT /api/Profiles/{id}/search-defaults</c> (R85), in <c>none</c> mode as the Owner unless a test says otherwise.</summary>
public sealed class SearchDefaultsTests
{
    private sealed record SearchDefaults(string? Uploaded, string? Length, List<string>? Features, string? Order, string? Sort, string? SortDirection)
    {
        public bool SameAs(SearchDefaults? other) =>
            other is not null && Uploaded == other.Uploaded && Length == other.Length && Order == other.Order
            && Sort == other.Sort && SortDirection == other.SortDirection
            && (Features ?? []).SequenceEqual(other.Features ?? []);
    }

    private static readonly SearchDefaults None = new(null, null, [], null, null, null);

    private sealed record Defaults(string? DownloadKind, int? MaxHeight, string? Container);

    private sealed record ProfileView(Guid Id, string Name, bool Current, Defaults? Defaults, SearchDefaults? SearchDefaults);

    private static async Task<List<ProfileView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles"))!;

    [Fact]
    public async Task ANewProfile_HasNoSearchDefaults()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var first = Assert.Single(await List(client));

        Assert.True(None.SameAs(first.SearchDefaults), $"got {first.SearchDefaults}");
    }

    [Fact]
    public async Task SearchDefaults_AreStoredAndCleared()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        var download = new Defaults("merge", 720, "mp4");
        await client.PutAsJsonAsync($"/api/Profiles/{home.Id}/defaults", download);
        var wanted = new SearchDefaults("week", "long", ["hd", "subtitles"], "views", "date", "desc");

        var stored = await SetSearchDefaults(client, home.Id, wanted);

        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        var answered = (await stored.Content.ReadFromJsonAsync<ProfileView>())!;
        Assert.True(wanted.SameAs(answered.SearchDefaults), $"answered {answered.SearchDefaults}");
        var read = Assert.Single(await List(client), profile => profile.Id == home.Id);
        Assert.True(wanted.SameAs(read.SearchDefaults), $"read {read.SearchDefaults}");
        Assert.Equal(download, read.Defaults);

        var cleared = await SetSearchDefaults(client, home.Id, new SearchDefaults(null, null, null, null, null, null));

        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.True(None.SameAs(await SearchDefaultsOf(client, home.Id)));
        Assert.Equal(download, Assert.Single(await List(client)).Defaults);
    }

    [Theory]
    [InlineData("decade", null, null, null, null, "upload period")]
    [InlineData(null, null, "3d", null, null, "feature")]
    [InlineData(null, null, null, "date", null, "order")]
    [InlineData(null, null, null, null, "likes", "sort")]
    [InlineData(null, null, null, null, "up", "direction")]
    public async Task UnknownValues_AreRefused(string? uploaded, string? length, string? feature, string? order, string? sortOrDirection, string named)
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        var stored = new SearchDefaults("month", "short", ["4k"], "views", "title", "asc");
        await SetSearchDefaults(client, home.Id, stored);
        var (sort, direction) = named == "direction" ? ("views", sortOrDirection) : (sortOrDirection, null);

        var answer = await SetSearchDefaults(client, home.Id,
            new SearchDefaults(uploaded, length, feature is null ? [] : [feature], order, sort, direction));

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains(named, await answer.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.True(stored.SameAs(await SearchDefaultsOf(client, home.Id)));
    }

    [Fact]
    public async Task AnotherUsersProfile_IsNotFound()
    {
        await using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var home = Assert.Single(await List(owner));
        var wanted = new SearchDefaults("week", null, [], null, null, null);

        var othersProfile = await SetSearchDefaults(other, home.Id, wanted);
        var unknownProfile = await SetSearchDefaults(owner, Guid.NewGuid(), wanted);

        Assert.Equal(HttpStatusCode.NotFound, othersProfile.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownProfile.StatusCode);
        Assert.True(None.SameAs(await SearchDefaultsOf(owner, home.Id)));
    }

    private static Task<HttpResponseMessage> SetSearchDefaults(HttpClient client, Guid id, SearchDefaults defaults) =>
        client.PutAsJsonAsync($"/api/Profiles/{id}/search-defaults", defaults);

    private static async Task<SearchDefaults?> SearchDefaultsOf(HttpClient client, Guid id) =>
        Assert.Single(await List(client), profile => profile.Id == id).SearchDefaults;
}
