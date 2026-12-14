using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class ChannelResultParserTests
{
    private static readonly string[] ChannelSearchLines = Fixture.ReadLines("search-channels.jsonl");

    [Fact]
    public void Parses_channel_line()
    {
        var result = ChannelResultParser.Parse(ChannelSearchLines[0]);

        Assert.NotNull(result);
        Assert.Equal("UCSJ4gkVC6NrvII8umztf0Ow", result.Id);
        Assert.Equal("Lofi Girl", result.Title);
        Assert.Equal("@LofiGirl", result.Handle);
        Assert.Equal(15800000, result.Followers);
        Assert.True(result.Verified);
        Assert.Equal("Lofi House is now available!", result.Description);
        Assert.StartsWith("https://yt3.ggpht.com/REcZL_LGu0DaDaC-G7VIbN0uE_5l-i_dw6ZvOE", result.Thumbnail);
        Assert.Contains("=s88-", result.Thumbnail);
        Assert.Equal("https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow", result.WebpageUrl);
    }

    [Fact]
    public void Parses_every_line_of_saved_channel_search()
    {
        var results = ChannelSearchLines.Select(ChannelResultParser.Parse).ToList();

        Assert.All(results, Assert.NotNull);
        Assert.Equal("UCQwT27IXqizNybNL3ShB51w", results[^1]?.Id);
    }

    [Fact]
    public void Avatar_without_scheme_gets_https_and_name_is_trimmed()
    {
        var xuanlofi = ChannelResultParser.Parse(ChannelSearchLines[2]);
        var lofiSong = ChannelResultParser.Parse(ChannelSearchLines[3]);

        Assert.StartsWith("https://yt3.ggpht.com/E3w2abZrkdWwxhEeklp1Fkmlz8HGYw", xuanlofi?.Thumbnail);
        Assert.False(xuanlofi?.Verified);
        Assert.Equal("Lofi Song", lofiSong?.Title);
    }

    [Fact]
    public void Topic_channel_has_no_handle_or_followers()
    {
        var result = ChannelResultParser.Parse(ChannelSearchLines[1]);

        Assert.NotNull(result);
        Assert.Equal("Lofi Girl - Topic", result.Title);
        Assert.Null(result.Handle);
        Assert.Null(result.Followers);
        Assert.False(result.Verified);
    }

    [Theory]
    [InlineData("""{"ie_key":"Youtube","id":"YOJsKatW-Ts","title":"a video","duration":1151}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"PLaklDK5Yxuss","title":"a playlist","url":"https://www.youtube.com/playlist?list=PLaklDK5Yxuss"}""")]
    [InlineData("""{"id":"UCSJ4gkVC6NrvII8umztf0Ow","title":"no ie_key","url":"https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","title":"no id","url":"https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"UCSJ4gkVC6NrvII8umztf0Ow","title":" ","url":"https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"UCSJ4gkVC6NrvII8umztf0Ow","title":"no url"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"UCx",""")]
    [InlineData("")]
    public void Drops_non_channels_and_incomplete_lines(string line)
    {
        Assert.Null(ChannelResultParser.Parse(line));
    }
}
