using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReelNest.Api.Accounts;
using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary><c>/api/Profiles</c> (R44-R47), in <c>none</c> mode as the Owner unless a test says otherwise.</summary>
public sealed class ProfilesEndpointTests
{
    private sealed record ProfileView(Guid Id, string Name, bool Current);

    private sealed record Problem(string? Detail);

    private static async Task<string?> DetailOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>())?.Detail;

    private static Task<List<ProfileView>?> List(HttpClient client) =>
        client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles");

    private static List<Profile> Rows(TestApp app)
    {
        using var scope = app.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ProfilesDbContext>().Profiles.AsNoTracking().ToList();
    }

    [Fact]
    public async Task FirstRead_CreatesDefault()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();

        var first = await List(client);
        var second = await List(client);

        var profile = Assert.Single(first!);
        Assert.Equal("Default", profile.Name);
        Assert.True(profile.Current);
        Assert.Equal(first, second);
        Assert.Equal(OwnerUser.Id, Assert.Single(Rows(app)).UserId);
    }

    [Fact]
    public async Task ConcurrentFirstReads_CreateOneDefault()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();

        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => client.GetAsync("/api/Profiles")));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        Assert.Equal("Default", Assert.Single(Rows(app)).Name);
    }

    [Fact]
    public async Task CreateRenameDelete()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();

        var created = await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var kids = await created.Content.ReadFromJsonAsync<ProfileView>();
        Assert.Equal("Kids", kids!.Name);
        Assert.False(kids.Current);
        Assert.Equal(["Default", "Kids"], (await List(client))!.Select(profile => profile.Name));

        var renamed = await client.PutAsJsonAsync($"/api/Profiles/{kids.Id}", new { name = "Children" });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(kids with { Name = "Children" }, await renamed.Content.ReadFromJsonAsync<ProfileView>());

        var deleted = await client.DeleteAsync($"/api/Profiles/{kids.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(["Default"], (await List(client))!.Select(profile => profile.Name));
    }

    [Fact]
    public async Task Refusals()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var unknown = Guid.NewGuid();

        var empty = await client.PostAsJsonAsync("/api/Profiles", new { name = "" });
        var taken = await client.PostAsJsonAsync("/api/Profiles", new { name = "default" });
        var last = await client.DeleteAsync($"/api/Profiles/{(await List(client))![0].Id}");
        var renameUnknown = await client.PutAsJsonAsync($"/api/Profiles/{unknown}", new { name = "Kids" });
        var deleteUnknown = await client.DeleteAsync($"/api/Profiles/{unknown}");

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("A profile name has 1 to 40 characters", await DetailOf(empty));
        Assert.Equal(HttpStatusCode.BadRequest, taken.StatusCode);
        Assert.Equal("There is already a profile named Default", await DetailOf(taken));
        Assert.Equal(HttpStatusCode.Conflict, last.StatusCode);
        Assert.Equal("The last profile cannot be deleted", await DetailOf(last));
        Assert.Equal(HttpStatusCode.NotFound, renameUnknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteUnknown.StatusCode);
        Assert.Equal(["Default"], (await List(client))!.Select(profile => profile.Name));
    }

    [Fact]
    public async Task OtherUsersProfile_IsNotFound()
    {
        using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var ownersDefault = Assert.Single((await List(owner))!);
        await other.PostAsJsonAsync("/api/Profiles", new { name = "Mine" });

        var othersList = await List(other);
        var rename = await other.PutAsJsonAsync($"/api/Profiles/{ownersDefault.Id}", new { name = "Taken" });
        var delete = await other.DeleteAsync($"/api/Profiles/{ownersDefault.Id}");

        Assert.Equal(["Default", "Mine"], othersList!.Select(profile => profile.Name));
        Assert.DoesNotContain(othersList!, profile => profile.Id == ownersDefault.Id);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal([ownersDefault], await List(owner));
    }

    // Review at close: both requests passed the in-memory check; the unique index refused the second with a 500.
    [Fact]
    public async Task ConcurrentCreates_OfOneName_AddItOnce()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        await List(client);

        var answers = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.Created);
        foreach (var refused in answers.Where(answer => answer.StatusCode != HttpStatusCode.Created))
        {
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("There is already a profile named Kids", await DetailOf(refused));
        }
        Assert.Equal(["Default", "Kids"], (await List(client))!.Select(profile => profile.Name));
    }

    // Review at close: deleting the last two profiles at once removed both (R45).
    [Fact]
    public async Task ConcurrentDeletes_OfTheLastTwo_KeepOne()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        await List(client);

        for (var round = 0; round < 10; round++)
        {
            await client.PostAsJsonAsync("/api/Profiles", new { name = $"Profile {round}" });
            var ids = (await List(client))!.Select(profile => profile.Id).ToList();
            Assert.Equal(2, ids.Count);

            var answers = await Task.WhenAll(ids.Select(id => client.DeleteAsync($"/api/Profiles/{id}")));

            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
            Assert.Single((await List(client))!);
        }
    }

    private const string Cookie = "reelnest_profile";
    private const string OldCookie = "udownload_profile";

    /// <summary>The attributes of the profile cookie in a response, lower case, e.g. <c>httponly</c>, <c>samesite=lax</c>.</summary>
    private static string[]? CookieAttributes(HttpResponseMessage response, string name = Cookie)
    {
        var header = response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(value => value.StartsWith(name + "=")) : null;
        return header?.Split("; ").Select(part => part.ToLowerInvariant()).ToArray();
    }

    private static HttpRequestMessage ListWithCookies(string cookies) =>
        new(HttpMethod.Get, "/api/Profiles") { Headers = { { "Cookie", cookies } } };

    /// <summary>The response deletes the cookie <paramref name="name"/>: empty and expired.</summary>
    private static void AssertDeleted(HttpResponseMessage response, string name)
    {
        var attributes = CookieAttributes(response, name);
        Assert.NotNull(attributes);
        Assert.Contains($"{name}=", attributes);
        Assert.Contains(attributes, part => part.StartsWith("expires=thu, 01 jan 1970"));
    }

    // INFRA-4 example 5 (R88).
    [Fact]
    public async Task OldProfileCookie_IsCurrentAndMoved()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { HandleCookies = false });
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();

        var answer = await client.SendAsync(ListWithCookies($"{OldCookie}={kids!.Id}"));

        var marks = (await answer.Content.ReadFromJsonAsync<List<ProfileView>>())!;
        Assert.Equal(kids.Id, Assert.Single(marks, profile => profile.Current).Id);
        var attributes = CookieAttributes(answer)!;
        Assert.Contains($"{Cookie}={kids.Id}", attributes);
        Assert.Contains("max-age=31536000", attributes);
        Assert.Contains("httponly", attributes);
        AssertDeleted(answer, OldCookie);
    }

    // INFRA-4 example 5 with a switch: the switch's cookie is the only one sent (R88).
    [Fact]
    public async Task OldProfileCookie_ThenSwitch_SendsOnlyTheSwitchedCookie()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { HandleCookies = false });
        var oldest = Assert.Single((await List(client))!);
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();

        var answer = await client.SendAsync(new HttpRequestMessage(HttpMethod.Put, "/api/Profiles/current")
        {
            Headers = { { "Cookie", $"{OldCookie}={oldest.Id}" } },
            Content = JsonContent.Create(new { id = kids!.Id }),
        });

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        var written = answer.Headers.GetValues("Set-Cookie").Where(value => value.StartsWith(Cookie + "="));
        Assert.Equal($"{Cookie}={kids.Id}", Assert.Single(written).Split(';')[0]);
        AssertDeleted(answer, OldCookie);
    }

    // INFRA-4 example 6 (R88).
    [Fact]
    public async Task BothProfileCookies_NewOneWins()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { HandleCookies = false });
        var oldest = Assert.Single((await List(client))!);
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();

        var answer = await client.SendAsync(ListWithCookies($"{OldCookie}={oldest.Id}; {Cookie}={kids!.Id}"));

        var marks = (await answer.Content.ReadFromJsonAsync<List<ProfileView>>())!;
        Assert.Equal(kids.Id, Assert.Single(marks, profile => profile.Current).Id);
        Assert.Null(CookieAttributes(answer));
        AssertDeleted(answer, OldCookie);
    }

    // INFRA-4 example 7 (R88 with R47, R50).
    [Fact]
    public async Task OldProfileCookie_OfAnotherUser_IsIgnored()
    {
        using var app = TestUsers.App();
        using var owner = app.CreateClient(new() { HandleCookies = false });
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var oldest = Assert.Single((await List(owner))!);
        var othersProfile = Assert.Single((await List(other))!);

        var answer = await owner.SendAsync(ListWithCookies($"{OldCookie}={othersProfile.Id}"));

        var marks = (await answer.Content.ReadFromJsonAsync<List<ProfileView>>())!;
        Assert.Equal(oldest.Id, Assert.Single(marks, profile => profile.Current).Id);
        AssertDeleted(answer, OldCookie);
    }

    private static Task<HttpResponseMessage> Switch(HttpClient client, object body) =>
        client.PutAsJsonAsync("/api/Profiles/current", body);

    // USER-5 example 2.
    [Fact]
    public async Task Switch_SetsTheCookie_AndTheListFollowsIt()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();

        var answer = await Switch(client, new { id = kids!.Id });

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        var attributes = CookieAttributes(answer)!;
        Assert.Contains($"{Cookie}={kids.Id}", attributes);
        Assert.Contains("max-age=31536000", attributes);
        Assert.Contains("path=/", attributes);
        Assert.Contains("samesite=lax", attributes);
        Assert.Contains("httponly", attributes);
        Assert.DoesNotContain("secure", attributes);
        Assert.Equal(["Default", "Kids"], (await List(client))!.Select(profile => profile.Name));
        Assert.Equal(["Kids"], (await List(client))!.Where(profile => profile.Current).Select(profile => profile.Name));
    }

    // USER-5 example 3.
    [Fact]
    public async Task Switch_OverHttps_IsSecureAndCrossSite()
    {
        using var app = new TestApp();
        using var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();

        var answer = await Switch(client, new { id = kids!.Id });

        var attributes = CookieAttributes(answer)!;
        Assert.Contains("secure", attributes);
        Assert.Contains("samesite=none", attributes);
        Assert.Contains("httponly", attributes);
    }

    // USER-5 example 4.
    [Fact]
    public async Task StaleCookie_FallsBackToTheOldest()
    {
        using var app = TestUsers.App();
        using var owner = app.CreateClient(new() { HandleCookies = false });
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        var oldest = Assert.Single((await List(owner))!);
        var othersProfile = Assert.Single((await List(other))!);
        var deleted = Guid.NewGuid();

        foreach (var value in new[] { deleted.ToString(), "abc", "", othersProfile.Id.ToString() })
        {
            HttpRequestMessage Request(HttpMethod method, string url, object? body = null) =>
                new(method, url) { Headers = { { "Cookie", $"{Cookie}={value}" } }, Content = body is null ? null : JsonContent.Create(body) };

            var list = await owner.SendAsync(Request(HttpMethod.Get, "/api/Profiles"));
            var added = await owner.SendAsync(Request(HttpMethod.Post, "/api/Profiles", new { name = $"P{Guid.NewGuid():N}"[..8] }));
            var renamed = await owner.SendAsync(Request(HttpMethod.Put, $"/api/Profiles/{oldest.Id}", new { name = "Default" }));

            Assert.All([list, added, renamed], answer => Assert.Null(CookieAttributes(answer)));
            var marks = (await list.Content.ReadFromJsonAsync<List<ProfileView>>())!;
            Assert.Equal(oldest.Id, Assert.Single(marks, profile => profile.Current).Id);
            Assert.False((await added.Content.ReadFromJsonAsync<ProfileView>())!.Current);
            Assert.True((await renamed.Content.ReadFromJsonAsync<ProfileView>())!.Current);
        }
    }

    // USER-5 example 4, deleting the profile the cookie names (R47).
    [Fact]
    public async Task DeletingTheCurrentProfile_MakesTheOldestCurrent()
    {
        using var app = new TestApp();
        using var client = app.CreateClient();
        var kids = await (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).Content.ReadFromJsonAsync<ProfileView>();
        await Switch(client, new { id = kids!.Id });

        await client.DeleteAsync($"/api/Profiles/{kids.Id}");

        Assert.Equal(["Default"], (await List(client))!.Where(profile => profile.Current).Select(profile => profile.Name));
    }

    // USER-5 example 5.
    [Fact]
    public async Task Switch_Refusals()
    {
        using var app = TestUsers.App();
        using var owner = app.CreateClient();
        using var other = app.CreateClient();
        other.DefaultRequestHeaders.Add(TestUsers.Header, Guid.NewGuid().ToString());
        await List(owner);
        var othersProfile = Assert.Single((await List(other))!);

        var unknown = await Switch(owner, new { id = Guid.NewGuid() });
        var anotherUsers = await Switch(owner, new { id = othersProfile.Id });
        var noBody = await owner.PutAsync("/api/Profiles/current", new StringContent("", System.Text.Encoding.UTF8, "application/json"));
        var notAnId = await Switch(owner, new { id = "x" });
        var noId = await Switch(owner, new { });

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, anotherUsers.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noBody.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notAnId.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noId.StatusCode);
        Assert.All([unknown, anotherUsers, noBody, notAnId, noId], answer => Assert.Null(CookieAttributes(answer)));
    }
}
