using UtubeRest.Service;

namespace UtubeRest.Tests;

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
    [InlineData(10000)]
    [InlineData(600)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Count_is_capped_at_600(int count)
    {
        var command = SearchCommand.Build("x", count, "");

        Assert.EndsWith("'ytsearch600:x'", command);
    }
}
