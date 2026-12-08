using UtubeRest.Service;

namespace UtubeRest.Tests;

public class ChannelResultsTests
{
    private static readonly string[] ChannelSearchLines = Fixture.ReadLines("search-channels.jsonl");

    [Theory]
    [InlineData("girl", new[] { "UCSJ4gkVC6NrvII8umztf0Ow", "UCi5YpRRZmwegT235crEZ2YQ", "UCgPev1KKSCMbnNRsvN83Hag" })]
    [InlineData("/^(xuan|fizzee)/", new[] { "UCZrxHlrFE6lGo9qrG15atBg", "UCQwT27IXqizNybNL3ShB51w" })]
    public void Title_filter_and_listed_once(string title, string[] expectedIds)
    {
        var results = new ChannelResults(SearchFilter.Create(title: title));

        var listed = ChannelSearchLines.Concat(ChannelSearchLines)
            .Select(results.Accept)
            .OfType<ViewModel.ChannelResult>()
            .Select(c => c.Id);

        Assert.Equal(expectedIds, listed);
    }

    [Fact]
    public void Without_filter_every_channel_once_and_no_playlists()
    {
        var results = new ChannelResults();
        var playlist = Fixture.ReadLines("search-playlists.jsonl")[0];

        var listed = ChannelSearchLines.Append(playlist).Append(ChannelSearchLines[0]).Select(results.Accept).OfType<ViewModel.ChannelResult>();

        Assert.Equal(6, listed.Count());
    }
}
