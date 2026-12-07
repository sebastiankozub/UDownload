using UtubeRest.Service;
using UtubeRest.ViewModel;

namespace UtubeRest.Tests;

public class SearchFilterTests
{
    private static SearchResult Video(int? duration = null, long? views = null, string title = "t") =>
        new() { Id = "a", Title = title, Duration = duration, ViewCount = views };

    [Fact]
    public void No_filters_pass_everything()
    {
        Assert.True(SearchFilter.Create().Matches(Video()));
    }

    [Theory]
    [InlineData(60, 300, new[] { 60, 300 })]
    [InlineData(60, null, new[] { 60, 300, 301 })]
    [InlineData(null, 300, new[] { 59, 60, 300 })]
    public void Duration_range_includes_its_ends(int? min, int? max, int[] passing)
    {
        var filter = SearchFilter.Create(minDuration: min, maxDuration: max);

        int[] durations = [59, 60, 300, 301];

        Assert.Equal(passing, durations.Where(d => filter.Matches(Video(duration: d))));
    }

    [Fact]
    public void Minimum_views()
    {
        var filter = SearchFilter.Create(minViews: 1000);

        Assert.False(filter.Matches(Video(views: 999)));
        Assert.True(filter.Matches(Video(views: 1000)));
    }

    [Theory]
    [InlineData(60, null, null)]
    [InlineData(null, 300, null)]
    [InlineData(null, null, 1000L)]
    public void Unknown_value_does_not_pass(int? minDuration, int? maxDuration, long? minViews)
    {
        var filter = SearchFilter.Create(minDuration, maxDuration, minViews);

        Assert.False(filter.Matches(Video()));
    }

    [Fact]
    public void Title_contains_ignores_case()
    {
        var filter = SearchFilter.Create(title: "(live)");

        Assert.True(filter.Matches(Video(title: "Lofi (Live) Mix")));
        Assert.False(filter.Matches(Video(title: "Lofi Live Mix")));
    }

    [Fact]
    public void Title_between_slashes_is_a_regex()
    {
        var filter = SearchFilter.Create(title: "/remix|live/");

        string[] titles = ["Remix", "Live set", "Cover"];

        Assert.Equal(["Remix", "Live set"], titles.Where(t => filter.Matches(Video(title: t))));
    }

    [Theory]
    [InlineData(null, null, null, "/(/")]
    [InlineData(null, null, null, "/(?=a)/")]
    [InlineData(300, 60, null, null)]
    [InlineData(-1, null, null, null)]
    [InlineData(null, -1, null, null)]
    [InlineData(null, null, -1L, null)]
    public void Invalid_filter_is_rejected(int? minDuration, int? maxDuration, long? minViews, string? title)
    {
        var error = Assert.Throws<ArgumentException>(() => SearchFilter.Create(minDuration, maxDuration, minViews, title));

        Assert.NotEmpty(error.Message);
    }
}
