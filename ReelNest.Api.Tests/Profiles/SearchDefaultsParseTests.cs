using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>R85: search defaults take only the values video search offers.</summary>
public sealed class SearchDefaultsParseTests
{
    [Fact]
    public void NamedValues_AreAccepted_InAnyCase()
    {
        var parsed = SearchDefaults.Parse(" Week", "LONG", ["HD", "subtitles"], "views", "Date", "DESC");

        Assert.Equal(new SearchDefaults("week", "long", ["hd", "subtitles"], "views", "date", "desc"), parsed);
    }

    [Fact]
    public void NothingSet_IsNone()
    {
        Assert.Equal(SearchDefaults.None, SearchDefaults.Parse(null, "", null, null, null, null));
    }

    [Fact]
    public void LiveWithLength_IsRefused()
    {
        var refused = Assert.Throws<ProfileRefused>(() => SearchDefaults.Parse(null, "short", ["live"], null, null, null));

        Assert.Equal(ProfileRefusal.InvalidSearchDefaults, refused.Reason);
        Assert.Equal("Live cannot be combined with a length.", refused.Message);
    }

    [Theory]
    [InlineData("title", "asc")]
    [InlineData("views", "desc")]
    [InlineData("date", "desc")]
    [InlineData("duration", "desc")]
    public void MissingDirection_IsTheFirstOne(string sort, string first)
    {
        Assert.Equal(first, SearchDefaults.Parse(null, null, null, null, sort, null).SortDirection);
    }

    [Fact]
    public void Relevance_KeepsNoDirection()
    {
        var parsed = SearchDefaults.Parse(null, null, null, "relevance", "relevance", "desc");

        Assert.Equal(SearchDefaults.None, parsed);
    }

    [Theory]
    [InlineData("decade", null, null, null, null, null)]
    [InlineData(null, "huge", null, null, null, null)]
    [InlineData(null, null, "3d", null, null, null)]
    [InlineData(null, null, null, "date", null, null)]
    [InlineData(null, null, null, null, "likes", null)]
    [InlineData(null, null, null, null, "views", "up")]
    public void OtherValues_AreRefused(string? uploaded, string? length, string? feature, string? order, string? sort, string? direction)
    {
        var refused = Assert.Throws<ProfileRefused>(() =>
            SearchDefaults.Parse(uploaded, length, feature is null ? null : [feature], order, sort, direction));

        Assert.Equal(ProfileRefusal.InvalidSearchDefaults, refused.Reason);
    }
}
