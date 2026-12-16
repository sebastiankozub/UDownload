using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using ReelNest.Api.Tests.Accounts;

namespace ReelNest.Api.Tests.Storage;

/// <summary><c>GET /api/StreamStorage/folders</c>: each video folder with its size, for every signed-in user (R93).</summary>
public sealed class FolderSizesEndpointTests : IDisposable
{
    private sealed record Folder(string Name, long SizeBytes);

    private readonly DirectoryInfo _downloads = Directory.CreateTempSubdirectory("reelnest-folder-sizes-");

    public void Dispose() => _downloads.Delete(recursive: true);

    [Fact]
    public async Task Folders_ListEachTopFolderWithItsSize()
    {
        FolderSizesTests.AddExampleFiles(_downloads.FullName);
        await using var app = TestApp.Local(configure: b => b.UseSetting("Storage:DownloadsPath", _downloads.FullName));
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");
        using var ann = await Family.SignedIn(app, "ann@example.com");

        var response = await ann.GetAsync("/api/StreamStorage/folders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            [new Folder("abc", 115), new Folder("def", 30), new Folder("empty", 0)],
            (await response.Content.ReadFromJsonAsync<List<Folder>>())!);
    }

    [Fact]
    public async Task MissingDownloadsFolder_ListsNone()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"reelnest-missing-{Guid.NewGuid():N}");
        await using var app = new TestApp(builder => builder.UseSetting("Storage:DownloadsPath", missing));
        using var client = app.CreateClient();

        var response = await client.GetAsync("/api/StreamStorage/folders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<List<Folder>>())!);
    }
}
