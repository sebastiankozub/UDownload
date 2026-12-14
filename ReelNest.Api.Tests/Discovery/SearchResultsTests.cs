using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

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

        var listed = lines.Select(results.Accept).OfType<ReelNest.Api.Discovery.SearchResult>().ToList();

        Assert.Equal(["first", "second", "third"], listed.Select(r => r.Title));
    }

    [Fact]
    public void Limit_counts_listed_videos_only_and_says_when_full()
    {
        var results = new SearchResults(limit: 2);
        string[] lines =
        [
            """{"id":"a","title":"first"}""",
            """{"_type":"url","ie_key":"YoutubeTab","id":"PLx","title":"a playlist","url":"https://www.youtube.com/playlist?list=PLx"}""",
            """{"id":"a","title":"again"}""",
            """{"id":"b","title":"second"}""",
            """{"id":"c","title":"third"}""",
        ];

        var listed = lines.Select(results.Accept).OfType<ReelNest.Api.Discovery.SearchResult>().ToList();

        Assert.Equal(["first", "second"], listed.Select(r => r.Title));
        Assert.True(results.IsFull);
    }

    [Fact]
    public void Without_limit_never_full()
    {
        var results = new SearchResults();
        results.Accept("""{"id":"a","title":"first"}""");

        Assert.False(results.IsFull);
    }

    [Fact]
    public void Only_matching_results_are_listed()
    {
        var results = new SearchResults(SearchFilter.Create(minDuration: 60));
        string[] lines =
        [
            """{"id":"a","title":"short","duration":10}""",
            """{"id":"b","title":"long","duration":100}""",
            """{"id":"b","title":"long again","duration":100}""",
        ];

        var listed = lines.Select(results.Accept).OfType<ReelNest.Api.Discovery.SearchResult>().ToList();

        Assert.Equal(["long"], listed.Select(r => r.Title));
    }

    [Fact]
    public void A_length_filter_drops_unknown_duration()
    {
        var results = new SearchResults(source: SourceFilter.Create(length: "short"));
        string[] lines =
        [
            """{"id":"a","title":"live","live_status":"is_live"}""",
            """{"id":"b","title":"short","duration":100}""",
        ];

        var listed = lines.Select(results.Accept).OfType<ReelNest.Api.Discovery.SearchResult>().ToList();

        Assert.Equal(["short"], listed.Select(r => r.Title));
    }

    [Fact]
    public void Playlist_videos_are_videos()
    {
        var lines = Fixture.ReadLines("playlist-videos.jsonl");
        var results = new SearchResults();

        var listed = lines.Concat(lines).Select(results.Accept).OfType<SearchResult>().ToList();

        Assert.Equal(["YOJsKatW-Ts", "Xyj0Mq-YdUY", "XKDGZ-VWLMg", "A7Wo0MnC4z8"], listed.Select(v => v.Id));
        Assert.Equal(1151, listed[0].Duration);
        Assert.True(listed[0].DateIsApproximate);
        Assert.Equal(29, results.PlaylistCount);
    }

    [Fact]
    public void Channel_videos_are_videos()
    {
        var lines = Fixture.ReadLines("channel-videos.jsonl");
        var results = new SearchResults();

        var listed = lines.Concat(lines).Select(results.Accept).OfType<SearchResult>().ToList();

        Assert.Equal(["1rL3Fj80pCY", "suoo5_h3KWU", "nx32Ue0AAA0", "d3QQHqRmvH4"], listed.Select(v => v.Id));
        Assert.Equal(874, listed[0].Duration);
        Assert.Null(listed[0].ViewCount);
        Assert.Equal(536000, listed[1].ViewCount);
        Assert.True(listed[0].DateIsApproximate);
        Assert.Null(results.PlaylistCount);
    }
}
