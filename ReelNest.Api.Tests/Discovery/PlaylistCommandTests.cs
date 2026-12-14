using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class PlaylistCommandTests
{
    [Fact]
    public void Lists_playlist_videos()
    {
        var command = PlaylistCommand.Build("PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si", 20, "");

        Assert.Contains("--js-runtime node", command);
        Assert.Contains("--flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date", command);
        Assert.EndsWith("--dump-json --playlist-end 20 'https://www.youtube.com/playlist?list=PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si'", command);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void Count_is_capped_at_10000(int count)
    {
        Assert.Contains("--playlist-end 10000 ", PlaylistCommand.Build("RDCLAK5uy_nZ", count, ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("PL x")]
    [InlineData("PL';rm -rf /")]
    [InlineData("https://www.youtube.com/playlist?list=PLx")]
    [InlineData("PLx&index=2")]
    [InlineData("PLx\n")]
    public void Rejects_ids_that_are_not_ids(string id)
    {
        Assert.Throws<ArgumentException>(() => PlaylistCommand.Build(id, 20, ""));
    }
}
