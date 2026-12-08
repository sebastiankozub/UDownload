using UtubeRest.Options;
using UtubeRest.Service;

namespace UtubeRest.Tests;

public class StorageOptionsTests
{
    private static readonly AvYtManifest Manifest = new() { Id = "dQw4w9WgXcQ", Title = "Song", Formats = [], Duration = 212 };

    [Fact]
    public void DownloadTemplate_IsUnderTheConfiguredDownloadsFolder()
    {
        var storage = new StorageOptions { DownloadsPath = "/data/dl" };

        var location = YtService.OutputLocation(storage.DownloadsRoot, Manifest, videoFormatId: null, audioFormatId: "140");

        Assert.StartsWith("/data/dl/", location.Template);
        Assert.StartsWith("/data/dl/", location.Directory.Replace('\\', '/'));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void UnsetOrBlank_IsTheContainerDefault(string? path)
    {
        var storage = new StorageOptions { DownloadsPath = path };

        Assert.Equal("/home/app/downloads", storage.DownloadsRoot);
    }

    [Fact]
    public void TrailingSlash_IsDropped()
    {
        Assert.Equal("/data/dl", new StorageOptions { DownloadsPath = "/data/dl/" }.DownloadsRoot);
    }
}
