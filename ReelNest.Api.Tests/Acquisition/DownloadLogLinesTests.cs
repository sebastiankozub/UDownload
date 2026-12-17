using Microsoft.Extensions.Logging;
using ReelNest.Api.Acquisition;

namespace ReelNest.Api.Tests.Acquisition;

public class DownloadLogLinesTests
{
    private static readonly string[] Output = Fixture.ReadLines("download-output.txt");

    private static bool IsProgress(string line) =>
        line.StartsWith("[download] ", StringComparison.Ordinal) && line.Contains("% of ", StringComparison.Ordinal);

    private static List<string> LoggedOutput(DownloadLogLines log, IEnumerable<string> lines) =>
        lines.Where(line => log.Output(line) is not null).ToList();

    private static string Progress(string percent) => $"[download] {percent,5}% of  190.70KiB at    1.77MiB/s ETA 00:00";

    [Fact]
    public void Logs_every_line_that_is_not_progress()
    {
        var log = new DownloadLogLines();
        var others = Output.Where(line => !IsProgress(line)).ToList();

        Assert.Equal(15, others.Count);
        Assert.All(others, line => Assert.Equal(LogLevel.Information, log.Output(line)));
    }

    [Fact]
    public void Logs_the_line_that_reaches_each_next_ten_percent()
    {
        var log = new DownloadLogLines();
        var firstFile = Output[11..19];
        Assert.All(firstFile, line => Assert.True(IsProgress(line)));

        var logged = LoggedOutput(log, firstFile);

        Assert.Equal([Output[15], Output[16], Output[17], Output[18]], logged);
    }

    [Fact]
    public void Logs_the_finished_line_of_each_file()
    {
        var log = new DownloadLogLines();
        LoggedOutput(log, Output[10..19]);

        Assert.Equal("[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s", Output[19]);
        Assert.Equal(LogLevel.Information, log.Output(Output[19]));
    }

    [Fact]
    public void Counts_again_for_each_file()
    {
        var log = new DownloadLogLines();
        LoggedOutput(log, Output[10..20]);

        var logged = LoggedOutput(log, Output[20..31]);

        Assert.Equal([Output[20], Output[25], Output[26], Output[27], Output[28], Output[29], Output[30]], logged);
    }

    [Fact]
    public void Thins_a_real_download_to_twenty_six_lines()
    {
        Assert.Equal(34, Output.Length);

        var logged = LoggedOutput(new DownloadLogLines(), Output);

        // Skipped: 0.5, 1.6, 3.7, 7.9 % of the first file and 0.3, 1.0, 2.3, 5.0 % of the second.
        int[] skipped = [11, 12, 13, 14, 21, 22, 23, 24];
        var expected = Output.Where((_, index) => !skipped.Contains(index)).ToList();
        Assert.Equal(26, logged.Count);
        Assert.Equal(15, logged.Count(line => !IsProgress(line)));
        Assert.Equal(expected, logged);
    }

    [Fact]
    public void Thins_a_fragment_download_and_skips_a_percent_that_goes_back()
    {
        var fragments = Fixture.ReadLines("download-output-fragments.txt");
        Assert.Equal(40, fragments.Length);

        var logged = LoggedOutput(new DownloadLogLines(), fragments);

        // Logged: 15.1, 28.4, 40.6, 54.8 % of the first file (not 51.0 and 50.0 after 54.8),
        // 18.9, 28.2, 35.3, 41.1, 50.1 % of the second; both closing lines; every other line.
        int[] skipped = [9, 10, 11, 12, 16, 18, 19, 23, 24, 25, 26, 27, 32, 34, 35];
        var expected = fragments.Where((_, index) => !skipped.Contains(index)).ToList();
        Assert.Equal(25, logged.Count);
        Assert.Equal(expected, logged);
    }

    [Fact]
    public void Logs_one_line_per_ten_percent_with_small_steps()
    {
        var lines = new[] { "9.9", "10.0", "10.1", "19.9", "20.0" }.Select(Progress).ToList();

        var logged = LoggedOutput(new DownloadLogLines(), lines);

        Assert.Equal([lines[1], lines[4]], logged);
    }

    [Fact]
    public void Logs_one_line_for_a_jump_over_several_steps()
    {
        var lines = new[] { "5.0", "95.0", "99.0", "100.0" }.Select(Progress).ToList();

        var logged = LoggedOutput(new DownloadLogLines(), lines);

        Assert.Equal([lines[1], lines[3]], logged);
    }

    [Fact]
    public void Logs_warnings_and_errors_at_their_level()
    {
        var log = new DownloadLogLines();
        var playlist = Fixture.ReadLines("stderr-unknown-playlist.txt");
        var network = Fixture.ReadLines("stderr-network.txt");

        Assert.Equal(LogLevel.Warning, log.Error(playlist[0]));
        Assert.Equal(LogLevel.Error, log.Error(playlist[1]));
        Assert.Equal(LogLevel.Error, log.Error(network[0]));
        Assert.Equal(LogLevel.Information, log.Error("[debug] Command-line config: ['--newline']"));

        // A warning or an error never counts as progress: the 10 % line that follows is still logged.
        Assert.Equal(LogLevel.Warning, log.Error("WARNING: [download]  50.0% of  190.70KiB at    1.77MiB/s ETA 00:00"));
        Assert.Equal(LogLevel.Information, log.Output(Progress("10.0")));
    }
}
