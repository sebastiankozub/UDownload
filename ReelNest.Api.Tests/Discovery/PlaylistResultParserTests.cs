using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class PlaylistResultParserTests
{
    private static readonly string[] PlaylistSearchLines = Fixture.ReadLines("search-playlists.jsonl");

    [Fact]
    public void Parses_playlist_line()
    {
        var result = PlaylistResultParser.Parse(PlaylistSearchLines[2]);

        Assert.NotNull(result);
        Assert.Equal("PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si", result.Id);
        Assert.Equal("ＲＡＩＮＩＮＧ (Lofi HipHop)", result.Title);
        Assert.Equal("the bootleg boy", result.Channel);
        Assert.Equal("https://www.youtube.com/channel/UC0fiLCwTmAukotCXYnqfj0A", result.ChannelUrl);
        Assert.StartsWith("https://i.ytimg.com/vi/YOJsKatW-Ts/hq720.jpg?sqp=-oaymwEXCOg", result.Thumbnail);
        Assert.Equal("https://www.youtube.com/playlist?list=PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si", result.WebpageUrl);
    }

    [Fact]
    public void Parses_every_line_of_saved_playlist_search()
    {
        var results = PlaylistSearchLines.Select(PlaylistResultParser.Parse).ToList();

        Assert.All(results, Assert.NotNull);
        Assert.Equal("RDCLAK5uy_nZJzoZEBYRptA2XXskbxGTvKkevapT_F4", results[^1]?.Id);
    }

    [Theory]
    [InlineData("""{"ie_key":"Youtube","id":"YOJsKatW-Ts","title":"a video","duration":1151}""")]
    [InlineData("""{"id":"YOJsKatW-Ts","title":"a video without ie_key"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","title":"no id"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"PLx","title":" "}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"PLx",""")]
    [InlineData("")]
    // A channel or a radio mix is a youtube:tab entry too, but not one /playlist?list= can open.
    [InlineData("""{"ie_key":"YoutubeTab","id":"UC0fiLCwTmAukotCXYnqfj0A","title":"the bootleg boy","url":"https://www.youtube.com/channel/UC0fiLCwTmAukotCXYnqfj0A"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"RDdQw4w9WgXcQ","title":"Mix","url":"https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=RDdQw4w9WgXcQ"}""")]
    [InlineData("""{"ie_key":"YoutubeTab","id":"PLx","title":"no url"}""")]
    public void Drops_non_playlists_and_incomplete_lines(string line)
    {
        Assert.Null(PlaylistResultParser.Parse(line));
    }

    [Fact]
    public void Channel_may_be_missing()
    {
        var result = PlaylistResultParser.Parse(PlaylistSearchLines[5]);

        Assert.NotNull(result);
        Assert.Equal("PLisUszE0HnG4t6fLdlnuCY-Qztbeop17g", result.Id);
        Assert.Null(result.Channel);
        Assert.Null(result.ChannelUrl);
    }
}
