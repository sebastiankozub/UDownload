using UtubeRest.Service;

namespace UtubeRest.Tests;

public class PlaylistResultsTests
{
    private static readonly string[] PlaylistSearchLines = Fixture.ReadLines("search-playlists.jsonl");

    [Theory]
    [InlineData("lofi house", new[] { "PLaklDK5Yxuss", "PLmxm7yELedw-19LktYIv1OtVgisjLXo90" })]
    [InlineData("/^ＲＡＩＮＩＮＧ|flow/", new[] { "PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si", "RDCLAK5uy_nZJzoZEBYRptA2XXskbxGTvKkevapT_F4" })]
    public void Title_filter_and_listed_once(string title, string[] expectedIds)
    {
        var results = new PlaylistResults(SearchFilter.Create(title: title));

        var listed = PlaylistSearchLines.Concat(PlaylistSearchLines)
            .Select(results.Accept)
            .OfType<ViewModel.PlaylistResult>()
            .Select(p => p.Id);

        Assert.Equal(expectedIds, listed);
    }

    [Fact]
    public void Without_filter_every_playlist_once_and_no_videos()
    {
        var results = new PlaylistResults();
        var video = Fixture.ReadLines("playlist-videos.jsonl")[0];

        var listed = PlaylistSearchLines.Append(video).Append(PlaylistSearchLines[0]).Select(results.Accept).OfType<ViewModel.PlaylistResult>();

        Assert.Equal(7, listed.Count());
    }
}
