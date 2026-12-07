using UtubeRest.Service;

namespace UtubeRest.Tests;

public class SearchResultsTests
{
    [Fact]
    public void Repeated_video_is_listed_once()
    {
        var results = new SearchResults();
        string[] lines =
        [
            """{"id":"a","title":"first"}""",
            """{"id":"b","title":"second"}""",
            """{"id":"a","title":"again"}""",
            """{"id":"c","title":"third"}""",
        ];

        var listed = lines.Select(results.Accept).OfType<UtubeRest.ViewModel.SearchResult>().ToList();

        Assert.Equal(["first", "second", "third"], listed.Select(r => r.Title));
    }
}
