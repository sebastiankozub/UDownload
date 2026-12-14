using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ReelNest.Api.Tests.Storage;

public class DiskSpaceEndpointTests
{
    private sealed record Space(long TotalBytes, long FreeBytes);

    private static TestApp WithDownloadsAt(string path) =>
        new TestApp(builder => builder.UseSetting("Storage:DownloadsPath", path));

    [Fact]
    public async Task Missing_folder_is_not_found()
    {
        using var factory = WithDownloadsAt(Path.Combine(Path.GetTempPath(), $"reelnest-missing-{Guid.NewGuid():N}"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/StreamStorage/space");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reports_total_and_free_bytes()
    {
        var folder = Directory.CreateTempSubdirectory("reelnest-space-");
        try
        {
            using var factory = WithDownloadsAt(folder.FullName);
            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/StreamStorage/space");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var space = (await response.Content.ReadFromJsonAsync<Space>())!;
            Assert.True(space.TotalBytes > 0);
            Assert.InRange(space.FreeBytes, 0, space.TotalBytes);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
