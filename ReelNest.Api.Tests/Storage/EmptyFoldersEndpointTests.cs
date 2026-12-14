using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReelNest.Api.Tests.Storage;

public class EmptyFoldersEndpointTests
{
    private sealed record Cleaned(int Removed);

    private static TestApp WithDownloadsAt(string path) =>
        new TestApp(builder => builder.UseSetting("Storage:DownloadsPath", path));

    private static async Task<Cleaned> CleanAsync(string downloadsPath)
    {
        using var factory = WithDownloadsAt(downloadsPath);
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/StreamStorage/empty-folders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Cleaned>())!;
    }

    [Fact]
    public async Task Reports_how_many_folders_were_removed()
    {
        var folder = Directory.CreateTempSubdirectory("reelnest-clean-");
        try
        {
            folder.CreateSubdirectory(Path.Combine("id", "audio"));
            folder.CreateSubdirectory("other");

            var cleaned = await CleanAsync(folder.FullName);

            Assert.Equal(3, cleaned.Removed);
            Assert.Empty(folder.EnumerateFileSystemInfos());
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Missing_folder_removes_nothing()
    {
        var cleaned = await CleanAsync(Path.Combine(Path.GetTempPath(), $"reelnest-missing-{Guid.NewGuid():N}"));

        Assert.Equal(0, cleaned.Removed);
    }
}
