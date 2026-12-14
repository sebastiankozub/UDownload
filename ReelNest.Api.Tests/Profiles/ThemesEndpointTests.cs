using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using ReelNest.Api.Tests.Accounts;

namespace ReelNest.Api.Tests.Profiles;

/// <summary><c>/api/Themes</c> (R76-R79), in <c>none</c> mode as the Owner, an admin, unless a test says otherwise.</summary>
public sealed class ThemesEndpointTests
{
    private sealed record ThemeView(string Id, string Name, string Primary, string Tertiary, bool BuiltIn, bool Enabled, bool Default);

    private sealed record Problem(string? Detail);

    private static async Task<List<ThemeView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<ThemeView>>("/api/Themes"))!;

    private static async Task<ThemeView> Theme(HttpClient client, string id) =>
        Assert.Single(await List(client), theme => theme.Id == id);

    private static Task<HttpResponseMessage> SetEnabled(HttpClient client, string id, bool enabled) =>
        client.PutAsJsonAsync($"/api/Themes/{id}/enabled", new { enabled });

    private static Task<HttpResponseMessage> MakeDefault(HttpClient client, string id) =>
        client.PutAsJsonAsync("/api/Themes/default", new { id });

    private static Task<HttpResponseMessage> Add(HttpClient client, string? name, string? primary = "#2e7d32", string? tertiary = "#8d6e63") =>
        client.PostAsJsonAsync("/api/Themes", new { name, primary, tertiary });

    private static TestApp WithSetting(string value) => new(builder => builder.UseSetting("Themes:Default", value));

    [Fact]
    public async Task AFreshInstall_ListsTheBuiltInThemes_AzureDefault()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var themes = await List(client);

        Assert.Equal(["azure", "green", "rose", "violet", "orange"], themes.Select(theme => theme.Id));
        Assert.Equal(["Azure", "Green", "Rose", "Violet", "Orange"], themes.Select(theme => theme.Name));
        Assert.All(themes, theme =>
        {
            Assert.True(theme.BuiltIn);
            Assert.True(theme.Enabled);
            Assert.Matches("^#[0-9a-f]{6}$", theme.Primary);
            Assert.Matches("^#[0-9a-f]{6}$", theme.Tertiary);
        });
        Assert.Equal("azure", Assert.Single(themes, theme => theme.Default).Id);
    }

    [Fact]
    public async Task TheAdminsDefault_WinsOverTheSetting()
    {
        await using var app = WithSetting("green");
        using var client = app.CreateClient();
        Assert.True((await Theme(client, "green")).Default);

        var answer = await MakeDefault(client, "rose");

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal("rose", Assert.Single(await List(client), theme => theme.Default).Id);
    }

    [Fact]
    public async Task DisablingTheDefault_IsRefused()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var violet = await SetEnabled(client, "violet", false);
        var azure = await SetEnabled(client, "azure", false);

        Assert.Equal(HttpStatusCode.NoContent, violet.StatusCode);
        Assert.False((await Theme(client, "violet")).Enabled);
        Assert.Equal(HttpStatusCode.Conflict, azure.StatusCode);
        Assert.True((await Theme(client, "azure")).Enabled);
    }

    [Fact]
    public async Task ADisabledTheme_CannotBeTheDefault()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        await SetEnabled(client, "violet", false);

        var answer = await MakeDefault(client, "violet");

        Assert.Equal(HttpStatusCode.Conflict, answer.StatusCode);
        Assert.Equal("azure", Assert.Single(await List(client), theme => theme.Default).Id);
    }

    [Fact]
    public async Task ADefaultWithoutAnId_Is400()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var answer = await client.PutAsJsonAsync("/api/Themes/default", new { });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    [Fact]
    public async Task AddingAnOwnTheme_FollowsTheRules()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var forest = await Add(client, "Forest", "#2E7D32", "#8d6e63");
        var taken = await Add(client, "  azure ");
        var blank = await Add(client, "  ");
        var tooLong = await Add(client, new string('x', 41));
        var badColour = await Add(client, "Moss", "green");

        Assert.Equal(HttpStatusCode.Created, forest.StatusCode);
        var added = (await forest.Content.ReadFromJsonAsync<ThemeView>())!;
        Assert.Equal(("Forest", "#2e7d32", "#8d6e63", false, true, false),
            (added.Name, added.Primary, added.Tertiary, added.BuiltIn, added.Enabled, added.Default));
        Assert.Equal(added, await Theme(client, added.Id));
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badColour.StatusCode);
        Assert.NotNull((await badColour.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.Equal(6, (await List(client)).Count);
    }

    [Fact]
    public async Task ParallelAddsOfOneName_AddItOnce()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();

        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Add(client, "Forest")));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.Created);
        Assert.All(answers.Where(answer => answer.StatusCode != HttpStatusCode.Created),
            answer => Assert.Equal(HttpStatusCode.Conflict, answer.StatusCode));
        Assert.Single(await List(client), theme => theme.Name == "Forest");
    }

    [Fact]
    public async Task DeletingATheme_FollowsTheRules()
    {
        await using var app = new TestApp();
        using var client = app.CreateClient();
        var forest = (await (await Add(client, "Forest")).Content.ReadFromJsonAsync<ThemeView>())!;
        await MakeDefault(client, forest.Id);

        var builtIn = await client.DeleteAsync("/api/Themes/rose");
        var theDefault = await client.DeleteAsync($"/api/Themes/{forest.Id}");
        var unknown = await client.DeleteAsync($"/api/Themes/{Guid.NewGuid()}");
        await MakeDefault(client, "azure");
        var deleted = await client.DeleteAsync($"/api/Themes/{forest.Id}");

        Assert.Equal(HttpStatusCode.Conflict, builtIn.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, theDefault.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.DoesNotContain(await List(client), theme => theme.Id == forest.Id);
    }

    [Fact]
    public async Task AMember_CannotChangeThemes()
    {
        await using var app = TestApp.Local();
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");
        using var ann = await Family.SignedIn(app, "ann@example.com");
        var before = await List(owner);

        var answers = new[]
        {
            await MakeDefault(ann, "rose"),
            await SetEnabled(ann, "violet", false),
            await Add(ann, "Forest"),
            await ann.DeleteAsync("/api/Themes/green"),
        };

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Forbidden, answer.StatusCode));
        Assert.Equal(before, await List(ann));
    }
}
