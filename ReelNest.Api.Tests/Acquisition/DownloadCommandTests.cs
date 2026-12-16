using ReelNest.Api.Acquisition;
using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Tests.Acquisition;

public class DownloadCommandTests
{
    [Fact]
    public void Asks_for_one_line_per_progress_update()
    {
        var downloadArgs = YtDlpArgs.Download(new YtDlpOptions());

        var command = DownloadCommand.Build(
            "https://www.youtube.com/watch?v=jNQXAC9IVRw",
            "160+140",
            "/home/app/downloads/jNQXAC9IVRw/merge/q/%(title)s.[%(id)s].%(ext)s",
            downloadArgs);

        Assert.StartsWith("yt-dlp --js-runtime node ", command);
        Assert.Contains(" --newline", command);
        Assert.Contains(downloadArgs, command);
        Assert.Contains("-f '160+140'", command);
        Assert.Contains("-o '/home/app/downloads/jNQXAC9IVRw/merge/q/%(title)s.[%(id)s].%(ext)s'", command);
        Assert.EndsWith("'https://www.youtube.com/watch?v=jNQXAC9IVRw'", command);
    }
}
