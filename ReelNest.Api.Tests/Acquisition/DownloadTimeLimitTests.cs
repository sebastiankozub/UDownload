using ReelNest.Api.YtDlp;
using ReelNest.Api.Acquisition;

namespace ReelNest.Api.Tests.Acquisition;

/// <summary>A download gets its own, longer time limit than a search (a 1440p video at 2 MiB/s outlasts 10 minutes).</summary>
public class DownloadTimeLimitTests
{
    [Fact]
    public void Default_IsTwoHours()
    {
        Assert.Equal(TimeSpan.FromHours(2), new YtDlpOptions().DownloadTimeLimit());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void ZeroOrLess_IsTheDefault(int seconds)
    {
        Assert.Equal(TimeSpan.FromHours(2), new YtDlpOptions { DownloadTimeoutSeconds = seconds }.DownloadTimeLimit());
    }

    [Fact]
    public void Configured_IsUsed()
    {
        Assert.Equal(TimeSpan.FromMinutes(30), new YtDlpOptions { DownloadTimeoutSeconds = 1800 }.DownloadTimeLimit());
    }

    [Fact]
    public void SearchLimit_StaysTenMinutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), new YtDlpOptions().SearchTimeLimit());
        Assert.Equal(TimeSpan.FromMinutes(10), new YtDlpOptions { SearchTimeoutSeconds = 0 }.SearchTimeLimit());
    }

    [Fact]
    public void TimedOut_SaysSoWithTheLimitAndTheSetting()
    {
        var error = DownloadService.DownloadFailure(
            "https://www.youtube.com/watch?v=FKeltrQCBd4",
            new CommandOutcome(-1, "ERROR: one\nERROR: two\n", TimedOut: true),
            TimeSpan.FromMinutes(120));

        Assert.IsType<TimeoutException>(error);
        Assert.Contains("timed out after 120 minutes", error.Message);
        Assert.Contains("YtDlp:DownloadTimeoutSeconds", error.Message);
        Assert.Contains("ERROR: two", error.Message);
    }

    [Fact]
    public void Failed_KeepsTheExitCodeAndStderr()
    {
        var error = DownloadService.DownloadFailure(
            "https://www.youtube.com/watch?v=FKeltrQCBd4",
            new CommandOutcome(1, "ERROR: Requested format is not available\n", TimedOut: false),
            TimeSpan.FromHours(2));

        Assert.IsType<InvalidOperationException>(error);
        Assert.Contains("exit code 1", error.Message);
        Assert.Contains("Requested format is not available", error.Message);
    }
}
