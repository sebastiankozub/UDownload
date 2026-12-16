using System.Net;
using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>A profile's library grouping, <c>PUT /api/Profiles/{id}/library-grouping</c> (R92), in <c>none</c> mode as the Owner unless a test says otherwise.</summary>
public sealed class LibraryGroupingTests
{
    private sealed record LibraryGrouping(bool ByVideo);

    private sealed record ProfileView(Guid Id, string Name, bool Current, LibraryGrouping? LibraryGrouping);

    private static async Task<List<ProfileView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles"))!;

    [Fact]
    public async Task ANewProfile_IsNotGroupedByVideo()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var first = Assert.Single(await List(client));

        Assert.Equal(new LibraryGrouping(false), first.LibraryGrouping);
    }

    [Fact]
    public async Task Grouping_IsStoredAndSwitchedOff()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));

        var on = await SetGrouping(client, home.Id, new { byVideo = true });

        Assert.Equal(HttpStatusCode.OK, on.StatusCode);
        Assert.Equal(new LibraryGrouping(true), (await on.Content.ReadFromJsonAsync<ProfileView>())!.LibraryGrouping);
        Assert.Equal(new LibraryGrouping(true), await GroupingOf(client, home.Id));

        var off = await SetGrouping(client, home.Id, new { byVideo = false });

        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.Equal(new LibraryGrouping(false), (await off.Content.ReadFromJsonAsync<ProfileView>())!.LibraryGrouping);
        Assert.Equal(new LibraryGrouping(false), await GroupingOf(client, home.Id));
    }

    [Fact]
    public async Task AnotherUsersProfile_IsNotFound()
    {
        await using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var home = Assert.Single(await List(owner));

        var answer = await SetGrouping(other, home.Id, new { byVideo = true });

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Equal(new LibraryGrouping(false), await GroupingOf(owner, home.Id));
    }

    [Fact]
    public async Task MissingSwitch_IsRefused()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var home = Assert.Single(await List(client));
        await SetGrouping(client, home.Id, new { byVideo = true });

        var answer = await SetGrouping(client, home.Id, new { });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Equal(new LibraryGrouping(true), await GroupingOf(client, home.Id));
    }

    private static Task<HttpResponseMessage> SetGrouping(HttpClient client, Guid id, object body) =>
        client.PutAsJsonAsync($"/api/Profiles/{id}/library-grouping", body);

    private static async Task<LibraryGrouping?> GroupingOf(HttpClient client, Guid id) =>
        Assert.Single(await List(client), profile => profile.Id == id).LibraryGrouping;
}
