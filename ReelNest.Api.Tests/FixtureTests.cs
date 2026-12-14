namespace ReelNest.Api.Tests;

public class FixtureTests
{
    [Fact]
    public void Saved_flat_search_fixture_is_available_to_tests()
    {
        var lines = Fixture.ReadLines("search-flat-sample.jsonl");

        Assert.Equal(5, lines.Length);
    }
}
