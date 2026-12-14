using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class SearchFailureTests
{
    [Theory]
    [InlineData("")]
    [InlineData("WARNING: [youtube:search] Falling back to generic n function search\nWARNING: [youtube] Some formats may be missing\n")]
    public void CleanExit_IsNoFailure(string stderr)
    {
        Assert.Null(SearchFailure.From(exitCode: 0, stderr, timedOut: false));
    }

    [Fact]
    public void ErrorLine_IsTheMessage()
    {
        var stderr = string.Join("\n", Fixture.ReadLines("stderr-network.txt"));

        var failure = SearchFailure.From(exitCode: 1, stderr, timedOut: false);

        Assert.NotNull(failure);
        Assert.Equal(SearchFailure.Failed, failure.Kind);
        Assert.StartsWith("query \"test\" page 1: Unable to download API page:", failure.Message);
        Assert.DoesNotContain("please report", failure.Message);
        Assert.EndsWith("Connection refused\"))')).", failure.Message);
    }

    [Fact]
    public void EchoedQuery_IsNotAKnownMessage()
    {
        var stderr = "ERROR: query \"not a bot\" page 1: Unable to download API page: Connection refused";

        var failure = SearchFailure.From(exitCode: 1, stderr, timedOut: false);

        Assert.Equal(SearchFailure.Failed, failure?.Kind);
    }

    [Theory]
    [InlineData(0, "WARNING: [youtube] dQw4w9WgXcQ: Sign in to confirm you're not a bot. Use --cookies-from-browser or --cookies for the authentication.")]
    [InlineData(1, "ERROR: [youtube] dQw4w9WgXcQ: Sign in to confirm you’re not a bot. Use --cookies-from-browser or --cookies for the authentication.")]
    public void BotCheck_MeansCookies(int exitCode, string stderr)
    {
        var failure = SearchFailure.From(exitCode, stderr, timedOut: false);

        Assert.Equal(new SearchFailure(SearchFailure.Cookies, "YouTube asks to sign in: the cookies are missing or expired."), failure);
    }

    [Theory]
    [InlineData(0, "WARNING: [youtube] dQw4w9WgXcQ: n challenge solving failed: Some formats may be missing.")]
    [InlineData(0, "WARNING: [youtube] dQw4w9WgXcQ: Signature solving failed: Some formats may be missing.")]
    [InlineData(1, "ERROR: [youtube] dQw4w9WgXcQ: Requested format is not available. Only images are available for download.")]
    public void ChallengeFailure_MeansOutdated(int exitCode, string stderr)
    {
        var failure = SearchFailure.From(exitCode, stderr, timedOut: false);

        Assert.Equal(new SearchFailure(SearchFailure.Outdated, "yt-dlp is out of date: rebuild the image."), failure);
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(137, "WARNING: [youtube] x: Sign in to confirm you're not a bot.")]
    public void Timeout_WinsOverStderr(int exitCode, string stderr)
    {
        var failure = SearchFailure.From(exitCode, stderr, timedOut: true);

        Assert.Equal(
            new SearchFailure(SearchFailure.Timeout, "The search took longer than the time limit and was stopped."),
            failure);
    }

    [Fact]
    public void Unknown_playlist_fails()
    {
        var stderr = string.Join("\n", Fixture.ReadLines("stderr-unknown-playlist.txt"));

        var failure = SearchFailure.From(exitCode: 1, stderr, timedOut: false);

        Assert.NotNull(failure);
        Assert.Equal(SearchFailure.Failed, failure.Kind);
        Assert.StartsWith("[youtube:tab] PLdoesnotexist000: Unable to download API page: HTTP Error 400: Bad Request", failure.Message);
    }

    [Fact]
    public void Channel_without_videos_tab_fails()
    {
        var stderr = string.Join("\n", Fixture.ReadLines("stderr-channel-no-videos-tab.txt"));

        var failure = SearchFailure.From(exitCode: 1, stderr, timedOut: false);

        Assert.NotNull(failure);
        Assert.Equal(SearchFailure.Failed, failure.Kind);
        Assert.Equal("[youtube:tab] UCi5YpRRZmwegT235crEZ2YQ: This channel does not have a videos tab", failure.Message);
    }

    [Fact]
    public void Unknown_channel_fails()
    {
        var stderr = string.Join("\n", Fixture.ReadLines("stderr-unknown-channel.txt"));

        var failure = SearchFailure.From(exitCode: 1, stderr, timedOut: false);

        Assert.NotNull(failure);
        Assert.Equal(SearchFailure.Failed, failure.Kind);
        Assert.Equal("[youtube:tab] UCdoesnotexist0000000000: YouTube said: This channel does not exist.", failure.Message);
    }
}
