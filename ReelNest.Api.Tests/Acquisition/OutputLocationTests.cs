using ReelNest.Api.Discovery.Contracts;
using ReelNest.Api.Acquisition;

namespace ReelNest.Api.Tests.Acquisition;

public class OutputLocationTests
{
    private static (string Directory, string Template) Location(string videoId) =>
        DownloadService.OutputLocation(
            "/data/dl",
            new AvYtManifest { Id = videoId, Title = "Song", Formats = [], Duration = 212 },
            videoFormatId: null,
            audioFormatId: "140");

    [Fact]
    public void VideoFolder_IsTheVideoId()
    {
        var location = Location("dQw4w9WgXcQ");

        Assert.Equal("/data/dl/dQw4w9WgXcQ/audio/audio-140", location.Directory.Replace(Path.DirectorySeparatorChar, '/'));
        Assert.Equal("/data/dl/dQw4w9WgXcQ/audio/audio-140/%(title)s.[%(id)s].%(ext)s", location.Template);
    }

    [Fact]
    public void VideoFolder_KeepsDashes()
    {
        var location = Location("-a--b_Cdef-");

        Assert.StartsWith("/data/dl/-a--b_Cdef-/audio/", location.Template);
    }

    [Theory]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("")]
    public void VideoFolder_RefusesAnIdThatIsNoFolderName(string videoId)
    {
        Assert.Throws<InvalidOperationException>(() => Location(videoId));
    }

    [Fact]
    public void QualityFolder_TellsFormatsWithTheSameLabelApart()
    {
        var manifest = new AvYtManifest
        {
            Id = "otCpCn0l4Wo",
            Title = "Song",
            Duration = 212,
            Formats =
            [
                new() { FormatId = "137", FormatNote = "1080p", Vcodec = "avc1.640028" },
                new() { FormatId = "249", FormatNote = "low", Acodec = "opus" },
                new() { FormatId = "250", FormatNote = "low", Acodec = "opus" },
            ],
        };
        string Folder(string? video, string? audio) =>
            DownloadService.OutputLocation("/data/dl", manifest, video, audio).Template.Split('/')[^2];

        Assert.Equal("low-opus-249", Folder(null, "249"));
        Assert.Equal("low-opus-250", Folder(null, "250"));
        Assert.Equal("1080p-h264-137", Folder("137", null));
        Assert.Equal("1080p-h264-137+low-opus-250", Folder("137", "250"));
    }
}
