using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using ReelNest.Api.Tests.Accounts;

namespace ReelNest.Api.Tests.Storage;

/// <summary>Only an admin deletes a library item or removes empty folders, in every mode; listing stays open (R91).</summary>
public class AdminOnlyFilesTests : IDisposable
{
    private sealed record Problem(string? Detail);
    private sealed record Listed(string Path);
    private sealed record Cleaned(int Removed);

    private readonly DirectoryInfo _downloads = Directory.CreateTempSubdirectory("reelnest-admin-files-");

    public void Dispose() => _downloads.Delete(recursive: true);

    private TestApp LocalApp() =>
        TestApp.Local(configure: b => b.UseSetting("Storage:DownloadsPath", _downloads.FullName));

    private string AddFile(string name)
    {
        var path = Path.Combine(_downloads.FullName, name);
        File.WriteAllText(path, "video");
        return path;
    }

    private static async Task<HttpClient> Ann(TestApp app)
    {
        using var owner = await Family.Owner(app);
        await Family.Create(owner, "Ann", "ann@example.com");
        return await Family.SignedIn(app, "ann@example.com");
    }

    [Fact]
    public async Task AMember_CannotDeleteAFile()
    {
        var file = AddFile("a.mp4");
        await using var app = LocalApp();
        using var ann = await Ann(app);

        var response = await ann.DeleteAsync("/api/StreamStorage/files?path=a.mp4");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Only admins can delete files.", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public async Task AMember_CannotRemoveEmptyFolders()
    {
        var empty = _downloads.CreateSubdirectory(Path.Combine("x", "audio"));
        await using var app = LocalApp();
        using var ann = await Ann(app);

        var response = await ann.DeleteAsync("/api/StreamStorage/empty-folders");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Only admins can remove empty folders.", (await response.Content.ReadFromJsonAsync<Problem>())!.Detail);
        Assert.True(Directory.Exists(empty.FullName));
    }

    [Fact]
    public async Task AMember_StillListsFiles()
    {
        AddFile("a.mp4");
        await using var app = LocalApp();
        using var ann = await Ann(app);

        var response = await ann.GetAsync("/api/StreamStorage/files");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listed = (await response.Content.ReadFromJsonAsync<Listed[]>())!;
        Assert.Equal(["a.mp4"], listed.Select(item => item.Path));
    }

    [Fact]
    public async Task AnAdmin_DeletesAndCleans()
    {
        var file = AddFile("a.mp4");
        _downloads.CreateSubdirectory("x");
        await using var app = LocalApp();
        using var owner = await Family.Owner(app);

        var deleted = await owner.DeleteAsync("/api/StreamStorage/files?path=a.mp4");
        var cleaned = await owner.DeleteAsync("/api/StreamStorage/empty-folders");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(File.Exists(file));
        Assert.Equal(HttpStatusCode.OK, cleaned.StatusCode);
        Assert.Equal(1, (await cleaned.Content.ReadFromJsonAsync<Cleaned>())!.Removed);
    }

    [Fact]
    public async Task NoneMode_TheOwnerDeletesAsBefore()
    {
        var file = AddFile("a.mp4");
        await using var app = new TestApp(b => b.UseSetting("Storage:DownloadsPath", _downloads.FullName));
        using var client = app.CreateClient();

        var deleted = await client.DeleteAsync("/api/StreamStorage/files?path=a.mp4");
        var cleaned = await client.DeleteAsync("/api/StreamStorage/empty-folders");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(File.Exists(file));
        Assert.Equal(HttpStatusCode.OK, cleaned.StatusCode);
    }
}
