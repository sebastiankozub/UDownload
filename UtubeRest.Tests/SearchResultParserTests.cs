using UtubeRest.Service;

namespace UtubeRest.Tests;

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
}
