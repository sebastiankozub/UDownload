using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class SearchKindTests
{
    [Theory]
    [InlineData(null, false, false)]
    [InlineData("", false, false)]
    [InlineData("video", false, false)]
    [InlineData(" Playlist ", true, false)]
    [InlineData("CHANNEL", false, true)]
    public void Type_names_the_kind(string? type, bool isPlaylist, bool isChannel)
    {
        var kind = SearchKind.Create(type);

        Assert.Equal(isPlaylist, kind.IsPlaylist);
        Assert.Equal(isChannel, kind.IsChannel);
    }

    [Theory]
    [InlineData("foo")]
    [InlineData("channels")]
    public void Unknown_type_rejected(string type)
    {
        var ex = Assert.Throws<ArgumentException>(() => SearchKind.Create(type));
        Assert.Contains(type, ex.Message);
    }

    [Fact]
    public void Playlist_takes_phrase_count_and_title()
    {
        SearchKind.Create("playlist").CheckAgainst(SearchFilter.Create(title: "/rain/"), SourceFilter.Create());
    }

    public static TheoryData<SearchFilter, SourceFilter> FiltersPlaylistsDoNotTake => new()
    {
        { SearchFilter.Create(), SourceFilter.Create(uploaded: "week") },
        { SearchFilter.Create(), SourceFilter.Create(order: "views") },
        { SearchFilter.Create(minDuration: 60), SourceFilter.Create() },
        { SearchFilter.Create(maxDuration: 600), SourceFilter.Create() },
        { SearchFilter.Create(minViews: 1000), SourceFilter.Create() },
    };

    [Theory]
    [MemberData(nameof(FiltersPlaylistsDoNotTake))]
    public void Playlist_rejects_source_and_number_filters(SearchFilter filter, SourceFilter source)
    {
        Assert.Throws<ArgumentException>(() => SearchKind.Create("playlist").CheckAgainst(filter, source));
    }

    [Fact]
    public void Channel_takes_phrase_count_and_title()
    {
        SearchKind.Create("channel").CheckAgainst(SearchFilter.Create(title: "/girl/"), SourceFilter.Create());
    }

    [Theory]
    [MemberData(nameof(FiltersPlaylistsDoNotTake))]
    public void Channel_rejects_source_and_number_filters(SearchFilter filter, SourceFilter source)
    {
        var ex = Assert.Throws<ArgumentException>(() => SearchKind.Create("channel").CheckAgainst(filter, source));
        Assert.Contains("channel search", ex.Message);
    }

    [Fact]
    public void Video_takes_every_filter()
    {
        SearchKind.Create("video").CheckAgainst(SearchFilter.Create(minDuration: 60, minViews: 1), SourceFilter.Create(uploaded: "week"));
    }
}
