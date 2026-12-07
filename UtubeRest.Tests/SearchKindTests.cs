using UtubeRest.Service;

namespace UtubeRest.Tests;

public class SearchKindTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("video", false)]
    [InlineData(" Playlist ", true)]
    public void Type_names_the_kind(string? type, bool isPlaylist)
    {
        Assert.Equal(isPlaylist, SearchKind.Create(type).IsPlaylist);
    }

    [Theory]
    [InlineData("foo")]
    [InlineData("channel")]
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
    public void Video_takes_every_filter()
    {
        SearchKind.Create("video").CheckAgainst(SearchFilter.Create(minDuration: 60, minViews: 1), SourceFilter.Create(uploaded: "week"));
    }
}
