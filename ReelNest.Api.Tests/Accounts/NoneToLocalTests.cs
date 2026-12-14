using System.Net.Http.Json;

namespace ReelNest.Api.Tests.Accounts;

/// <summary>
/// Decision 005: switching from <c>none</c> to <c>local</c> keeps the owner's profiles; they carry the Owner's fixed id,
/// which the owner from <c>.env</c> gets, so nothing is copied.
/// </summary>
public sealed class NoneToLocalTests
{
    private sealed record ProfileView(Guid Id, string Name, bool Current);

    [Fact]
    public async Task ProfilesMadeInNoneMode_AreTheOwnersInLocalMode()
    {
        using var data = new TestDataFolder();
        List<ProfileView>? before;
        await using (var none = new TestApp(dataFolder: data))
        {
            using var client = none.CreateClient();
            (await client.PostAsJsonAsync("/api/Profiles", new { name = "Kids" })).EnsureSuccessStatusCode();
            before = await client.GetFromJsonAsync<List<ProfileView>>("/api/Profiles");
        }

        await using var local = TestApp.Local(data);
        using var owner = local.CreateClient();
        (await owner.PostAsJsonAsync("/api/Account/signin", new { email = TestApp.OwnerEmail, password = TestApp.OwnerPassword }))
            .EnsureSuccessStatusCode();
        var after = await owner.GetFromJsonAsync<List<ProfileView>>("/api/Profiles");

        Assert.Equal(["Default", "Kids"], before!.Select(p => p.Name).Order());
        Assert.Equal(before!.Select(p => p.Id).Order(), after!.Select(p => p.Id).Order());
    }
}
