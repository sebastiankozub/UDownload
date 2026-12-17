using ReelNest.Api.Acquisition;

namespace ReelNest.Api.Tests.Acquisition;

/// <summary>What a <c>yt-dlp</c> <c>[download]</c> line says about a job's progress (R96).</summary>
public class DownloadProgressTests
{
    private static readonly string[] Output = Fixture.ReadLines("download-output.txt");

    [Fact]
    public void Reads_a_progress_line()
    {
        Assert.Equal("[download]  16.3% of  190.70KiB at    1.86MiB/s ETA 00:00", Output[15]);

        var progress = DownloadProgress.Parse(Output[15]);

        Assert.Equal(new DownloadProgress(16.3, "190.70KiB", "1.86MiB/s", "00:00"), progress);
    }

    [Fact]
    public void Reads_the_closing_line_and_nothing_else()
    {
        Assert.Equal("[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s", Output[19]);

        Assert.Equal(new DownloadProgress(100, "190.70KiB", "252.45KiB/s", null), DownloadProgress.Parse(Output[19]));

        var others = Output.Where(line => !line.StartsWith("[download] ", StringComparison.Ordinal)
            || line.StartsWith("[download] Destination: ", StringComparison.Ordinal)).ToList();
        Assert.Equal(15, others.Count);
        Assert.Contains(others, line => line.StartsWith("[youtube]", StringComparison.Ordinal));
        Assert.Contains(others, line => line.StartsWith("[info]", StringComparison.Ordinal));
        Assert.Contains(others, line => line.StartsWith("[Merger]", StringComparison.Ordinal));
        Assert.Contains(others, line => line.StartsWith("Deleting original file", StringComparison.Ordinal));
        Assert.Equal(2, others.Count(DownloadProgress.IsDestination));
        Assert.All(others, line => Assert.Null(DownloadProgress.Parse(line)));
    }

    [Fact]
    public void Gives_no_progress_for_a_fragment_line_and_reads_its_closing_line()
    {
        // A DASH fragment download (formats=dashy): "~" sizes, "ETA Unknown" and "(frag N/M)". Its percent
        // even goes back (54.8, 51.0, 50.0), so the job's percent waits for the closing 100 % line (P3).
        var fragments = Fixture.ReadLines("download-output-fragments.txt");
        Assert.Equal("[download]   0.5% of ~ 190.70KiB at    1.67KiB/s ETA Unknown (frag 0/1)", fragments[9]);
        Assert.Equal("[download]  50.0% of ~ 381.40KiB at   36.27KiB/s ETA 00:04 (frag 1/1)", fragments[19]);

        var fragmentLines = fragments.Where(line => line.Contains("(frag ", StringComparison.Ordinal)).ToList();

        Assert.Equal(24, fragmentLines.Count);
        Assert.All(fragmentLines, line => Assert.Null(DownloadProgress.Parse(line)));
        Assert.Equal(new DownloadProgress(100, "190.70KiB", "38.68KiB/s", null), DownloadProgress.Parse(fragments[20]));
        Assert.Equal(new DownloadProgress(100, "302.04KiB", "39.76KiB/s", null), DownloadProgress.Parse(fragments[36]));
        Assert.Equal(2, fragments.Count(DownloadProgress.IsDestination));
    }
}
