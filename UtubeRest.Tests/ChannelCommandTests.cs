using UtubeRest.Service;

namespace UtubeRest.Tests;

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
