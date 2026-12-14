using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

public class SourceFilterTests
{
    [Fact]
    public void A_filter_also_asks_for_videos_only()
    {
        Assert.Equal("EgQIAxAB", SourceFilter.Create(uploaded: "week").Sp);
    }

    [Theory]
    [InlineData("hour", null, null, null, "EgQIARAB")]
    [InlineData("today", null, null, null, "EgQIAhAB")]
    [InlineData("week", null, null, null, "EgQIAxAB")]
    [InlineData("month", null, null, null, "EgQIBBAB")]
    [InlineData("year", null, null, null, "EgQIBRAB")]
    [InlineData(null, "short", null, null, "EgQQARgB")]
    [InlineData(null, "medium", null, null, "EgQQARgD")]
    [InlineData(null, "long", null, null, "EgQQARgC")]
    [InlineData(null, null, "hd", null, "EgQQASAB")]
    [InlineData(null, null, "subtitles", null, "EgQQASgB")]
    [InlineData(null, null, "live", null, "EgQQAUAB")]
    [InlineData(null, null, "4k", null, "EgQQAXAB")]
    [InlineData(null, null, null, "views", "CAMSAhAB")]
    [InlineData(null, null, null, "relevance", null)]
    public void Each_value_has_its_code(string? uploaded, string? length, string? features, string? order, string? sp)
    {
        Assert.Equal(sp, SourceFilter.Create(uploaded, length, features, order).Sp);
    }

    [Fact]
    public void Filters_and_order_combine()
    {
        Assert.Equal("CAMSBggFEAEYAQ%3D%3D", SourceFilter.Create(uploaded: "year", length: "short", order: "views").Sp);
    }

    [Theory]
    [InlineData(60, null)]
    [InlineData(null, 1800)]
    public void Live_is_rejected_with_a_local_duration(int? minDuration, int? maxDuration)
    {
        var source = SourceFilter.Create(features: "live");

        Assert.Throws<ArgumentException>(() => source.CheckAgainst(SearchFilter.Create(minDuration, maxDuration)));
    }

    [Fact]
    public void Values_are_read_from_the_request()
    {
        Assert.Null(SourceFilter.Create("", " ", "", "").Sp);
        Assert.Equal(SourceFilter.Create("week", "long", null, "views").Sp, SourceFilter.Create("Week", "LONG", null, "Views").Sp);
        // 12 06, videos only, hd, 4k
        Assert.Equal("EgYQASABcAE%3D", SourceFilter.Create(features: "4K, hd,4k").Sp);
    }

    [Theory]
    [InlineData("decade", null, null, null)]
    [InlineData(null, "tiny", null, null)]
    [InlineData(null, null, "hd,3d", null)]
    [InlineData(null, null, null, "date")]
    [InlineData(null, "long", "live", null)]
    public void Invalid_source_filter_is_rejected(string? uploaded, string? length, string? features, string? order)
    {
        var error = Assert.Throws<ArgumentException>(() => SourceFilter.Create(uploaded, length, features, order));

        Assert.NotEmpty(error.Message);
    }
}
