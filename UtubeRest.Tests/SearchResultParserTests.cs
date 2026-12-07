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
}
