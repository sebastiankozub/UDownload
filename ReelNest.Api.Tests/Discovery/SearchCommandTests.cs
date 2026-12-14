using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class SearchCommandTests
{
    [Fact]
    public void Search_is_flat_lazy_with_approximate_date()
    {
        var command = SearchCommand.Build("can't touch this", 20, "");

        Assert.Contains("--flat-playlist", command);
        Assert.Contains("--lazy-playlist", command);
        Assert.Contains("--extractor-args youtubetab:approximate_date", command);
        Assert.Contains("--dump-json", command);
        Assert.EndsWith("""'ytsearch20:can'"'"'t touch this'""", command);
    }

    [Theory]
    [InlineData(10001)]
    [InlineData(10000)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Count_is_capped_at_10000(int count)
    {
        var command = SearchCommand.Build("x", count, "");

        Assert.EndsWith("'ytsearch10000:x'", command);
    }

    [Fact]
    public void Pasted_filters_go_to_the_results_page()
    {
        var command = SearchCommand.BuildPasted("it's lofi", "EgIIAw==", "");

        // A pasted sp may bring playlists or channels that --playlist-end would count: the caller stops at count instead.
        Assert.Contains("--flat-playlist --lazy-playlist", command);
        Assert.DoesNotContain("--playlist-end", command);
        Assert.EndsWith("--dump-json 'https://www.youtube.com/results?search_query=it%27s%20lofi&sp=EgIIAw%3D%3D'", command);
    }

    [Fact]
    public void Without_source_filters_the_search_is_unchanged()
    {
        var command = SearchCommand.Build("x", 20, "", SourceFilter.Create());

        Assert.EndsWith("--dump-json 'ytsearch20:x'", command);
        Assert.DoesNotContain("--playlist-end", command);
    }

    [Fact]
    public void Source_filters_search_through_the_results_page()
    {
        var command = SearchCommand.Build("can't & #1", 20000, "", SourceFilter.Create(uploaded: "week"));

        Assert.Contains("--flat-playlist --lazy-playlist", command);
        Assert.Contains("--playlist-end 10000", command);
        Assert.EndsWith("'https://www.youtube.com/results?search_query=can%27t%20%26%20%231&sp=EgQIAxAB'", command);
    }

    [Fact]
    public void Playlist_search_asks_for_playlists()
    {
        var command = SearchCommand.BuildPlaylistSearch("lofi", 25, "");

        Assert.Contains("--flat-playlist --lazy-playlist", command);
        Assert.EndsWith("--dump-json --playlist-end 25 'https://www.youtube.com/results?search_query=lofi&sp=EgIQAw%3D%3D'", command);
    }

    [Fact]
    public void Playlist_search_phrase_stays_quoted()
    {
        var command = SearchCommand.BuildPlaylistSearch("can't; rm -rf", 0, "");

        Assert.EndsWith("--playlist-end 10000 'https://www.youtube.com/results?search_query=can%27t%3B%20rm%20-rf&sp=EgIQAw%3D%3D'", command);
    }

    [Fact]
    public void Channel_search_asks_for_channels()
    {
        var command = SearchCommand.BuildChannelSearch("lofi", 25, "");

        Assert.Contains("--flat-playlist --lazy-playlist", command);
        Assert.EndsWith("--dump-json --playlist-end 25 'https://www.youtube.com/results?search_query=lofi&sp=EgIQAg%3D%3D'", command);
    }

    [Fact]
    public void Channel_search_phrase_stays_quoted()
    {
        var command = SearchCommand.BuildChannelSearch("can't; rm -rf", 0, "");

        Assert.EndsWith("--playlist-end 10000 'https://www.youtube.com/results?search_query=can%27t%3B%20rm%20-rf&sp=EgIQAg%3D%3D'", command);
    }
}
