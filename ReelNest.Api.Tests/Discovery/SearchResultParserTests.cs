using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class SearchResultParserTests
{
    private static readonly string[] FlatSearchLines = Fixture.ReadLines("search-flat-sample.jsonl");

    [Fact]
    public void Parses_every_line_of_saved_flat_search()
    {
        var results = FlatSearchLines.Select(SearchResultParser.Parse).ToList();

        Assert.Equal(
            ["rFZHOHl-L8A", "n61ULEU7CO0", "ADEV7bZwCVY", "rDfawemZO_s", "uWzSqdcfPZw"],
            results.Select(r => r?.Id));
    }

    [Fact]
    public void Channel_search_lines_parse_as_videos_and_drop_playlists()
    {
        var results = Fixture.ReadLines("channel-search-videos.jsonl").Select(SearchResultParser.Parse).ToList();

        Assert.Equal(["4t4AQ15yj1M", null, "d3QQHqRmvH4", "suoo5_h3KWU"], results.Select(r => r?.Id));
        Assert.Equal("live", results[0]!.LiveStatus);
        Assert.Equal(73, results[2]!.Duration);
        Assert.Equal("Lofi Girl", results[2]!.Channel);
    }

    [Fact]
    public void Parses_video_fields()
    {
        var result = SearchResultParser.Parse(FlatSearchLines[1]);

        Assert.NotNull(result);
        Assert.Equal("n61ULEU7CO0", result.Id);
        Assert.Equal("Best of lofi hip hop 2021 ✨ [beats to relax/study to]", result.Title);
        Assert.Equal("Lofi Girl", result.Channel);
        Assert.Equal(22258, result.Duration);
        Assert.Equal(59165017, result.ViewCount);
        Assert.Equal("https://www.youtube.com/watch?v=n61ULEU7CO0", result.WebpageUrl);
    }

    [Fact]
    public void Live_entry_has_no_duration_or_views()
    {
        var result = SearchResultParser.Parse(FlatSearchLines[0]);

        Assert.NotNull(result);
        Assert.Equal("rFZHOHl-L8A", result.Id);
        Assert.Null(result.Duration);
        Assert.Null(result.ViewCount);
    }

    [Fact]
    public void Missing_webpage_url_falls_back_to_watch_url()
    {
        var result = SearchResultParser.Parse("""{"id":"abc","title":"t"}""");

        Assert.NotNull(result);
        Assert.Equal("https://www.youtube.com/watch?v=abc", result.WebpageUrl);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_line_gives_no_result(string line)
    {
        Assert.Null(SearchResultParser.Parse(line));
    }

    [Theory]
    [InlineData("""{"id":"abc","title":""}""")]
    [InlineData("""{"title":"t"}""")]
    [InlineData("""{"id":"","title":"t"}""")]
    [InlineData("""{"id":null,"title":"t"}""")]
    public void Line_without_id_or_title_gives_no_result(string line)
    {
        Assert.Null(SearchResultParser.Parse(line));
    }

    [Fact]
    public void Malformed_line_gives_no_result()
    {
        Assert.Null(SearchResultParser.Parse("WARNING: [youtube] Falling back to generic n function search"));
    }

    private static readonly string[] DatedLines = Fixture.ReadLines("search-flat-dated.jsonl");

    [Fact]
    public void Parses_flat_mode_details()
    {
        var result = SearchResultParser.Parse(DatedLines[0]);

        Assert.NotNull(result);
        Assert.Equal(new DateOnly(2022, 12, 7), result.UploadDate);
        Assert.True(result.DateIsApproximate);
        Assert.EndsWith("rs=AOn4CLBsbMTx1evh72jfc4JDtfDXYVhYNg", result.Thumbnail);
        Assert.Equal("https://www.youtube.com/channel/UCSJ4gkVC6NrvII8umztf0Ow", result.ChannelUrl);
        Assert.True(result.ChannelVerified);
        Assert.StartsWith("Listen on Spotify", result.Description);
    }

    [Fact]
    public void Live_entry_is_marked_live_and_undated()
    {
        var result = SearchResultParser.Parse(DatedLines[1]);

        Assert.NotNull(result);
        Assert.Equal("live", result.LiveStatus);
        Assert.Null(result.UploadDate);
        Assert.False(result.DateIsApproximate);
        Assert.Null(result.Duration);
        Assert.Null(result.ViewCount);
    }

    [Fact]
    public void Missing_details_stay_empty()
    {
        var result = SearchResultParser.Parse("""{"id":"abc","title":"t"}""");

        Assert.NotNull(result);
        Assert.Null(result.Thumbnail);
        Assert.Null(result.UploadDate);
        Assert.False(result.DateIsApproximate);
        Assert.Null(result.LiveStatus);
        Assert.False(result.ChannelVerified);
    }

    [Fact]
    public void Non_video_entry_is_dropped()
    {
        Assert.Null(SearchResultParser.Parse("""{"id":"PLabc","title":"A playlist","ie_key":"YoutubeTab"}"""));
    }

    [Fact]
    public void Fractional_numbers_do_not_drop_the_result()
    {
        var result = SearchResultParser.Parse("""{"id":"abc","title":"t","duration":212.0,"view_count":1500.0}""");

        Assert.NotNull(result);
        Assert.Equal(212, result.Duration);
        Assert.Equal(1500, result.ViewCount);
    }
}
