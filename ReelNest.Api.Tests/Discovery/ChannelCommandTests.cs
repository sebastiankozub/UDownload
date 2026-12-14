using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class ChannelCommandTests
{
    [Fact]
    public void Lists_channel_videos()
    {
        var command = ChannelCommand.Build("UCSJ4gkVC6NrvII8umztf0Ow", 20, "");

        Assert.Contains("--js-runtime node", command);
        Assert.Contains("--flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date", command);
        Assert.EndsWith("--dump-json --playlist-end 20 'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/videos'", command);
    }

    [Fact]
    public void No_phrase_lists_videos_tab()
    {
        var command = ChannelCommand.Build("UCSJ4gkVC6NrvII8umztf0Ow", 20, "", phrase: null);

        Assert.EndsWith("--playlist-end 20 'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/videos'", command);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Blank_phrase_lists_videos_tab(string phrase)
    {
        var command = ChannelCommand.Build("UCSJ4gkVC6NrvII8umztf0Ow", 20, "", phrase);

        Assert.EndsWith("'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/videos'", command);
    }

    [Fact]
    public void Phrase_searches_the_channel()
    {
        var command = ChannelCommand.Build("UCSJ4gkVC6NrvII8umztf0Ow", 20, "", "lofi live");

        // Playlist hits count toward --playlist-end but are dropped, so the count is kept by stopping yt-dlp instead.
        Assert.Contains("--flat-playlist --lazy-playlist", command);
        Assert.DoesNotContain("--playlist-end", command);
        Assert.EndsWith("--dump-json 'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/search?query=lofi%20live'", command);
    }

    [Fact]
    public void Phrase_is_encoded_and_quoted()
    {
        var command = ChannelCommand.Build("UCSJ4gkVC6NrvII8umztf0Ow", 20, "", "it's \"x\" & $(rm)");

        var url = command[command.IndexOf("'https://", StringComparison.Ordinal)..];
        Assert.Equal("'https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow/search?query=it%27s%20%22x%22%20%26%20%24%28rm%29'", url);
    }

    [Theory]
    [InlineData("x")]
    [InlineData("@LofiGirl")]
    public void Bad_id_with_phrase_is_rejected(string id)
    {
        Assert.Throws<ArgumentException>(() => ChannelCommand.Build(id, 20, "", "lofi"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void Count_is_capped_at_10000(int count)
    {
        Assert.Contains("--playlist-end 10000 ", ChannelCommand.Build("UC-nk8o0owSLRmOQXoFVfxCw", count, ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("UCx")]
    [InlineData("UCSJ4gkVC6NrvII8umztf0Owx")]
    [InlineData("PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si")]
    [InlineData("XXSJ4gkVC6NrvII8umztf0Ow")]
    [InlineData("@LofiGirl")]
    [InlineData("UCSJ4gkVC6NrvII8u';rm -rf")]
    [InlineData("https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow")]
    [InlineData("UCSJ4gkVC6NrvII8umztf0Ow\n")]
    public void Rejects_ids_that_are_not_channel_ids(string id)
    {
        Assert.Throws<ArgumentException>(() => ChannelCommand.Build(id, 20, ""));
    }
}
