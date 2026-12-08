using UtubeRest.Service;

namespace UtubeRest.Tests;

public class PastedUrlTests
{
    private const string ChannelId = "UCSJ4gkVC6NrvII8umztf0Ow";
    private const string PlaylistId = "PLOzDu-MXXLlgKMA3S2FXY_XVyDrukc0si";

    [Fact]
    public void Search_link_gives_its_phrase()
    {
        var link = PastedUrl.Parse("https://www.youtube.com/results?search_query=lofi+girl");

        Assert.Equal(PastedUrl.Search, link.Kind);
        Assert.Equal("lofi girl", link.Query);
        Assert.Null(link.Sp);
        Assert.Equal(SearchCommand.Build("lofi girl", 20, ""), link.Build(20, ""));
    }

    [Theory]
    [InlineData("EgIIAw%253D%253D")] // as YouTube's address bar has it
    [InlineData("EgIIAw%3D%3D")]
    public void Search_link_keeps_its_filters(string sp)
    {
        var link = PastedUrl.Parse($"https://www.youtube.com/results?search_query=lofi+girl&sp={sp}");

        Assert.Equal("EgIIAw==", link.Sp);
        var command = link.Build(20, "");
        Assert.DoesNotContain("--playlist-end", command);
        Assert.EndsWith("--dump-json 'https://www.youtube.com/results?search_query=lofi%20girl&sp=EgIIAw%3D%3D'", command);
    }

    [Theory]
    [InlineData("https://www.youtube.com/results?search_query=")]
    [InlineData("https://www.youtube.com/results?search_query=+++")]
    [InlineData("https://www.youtube.com/results")]
    [InlineData("https://www.youtube.com/results?search_query=x&sp=x%27%3Brm+-rf")]
    [InlineData("https://www.youtube.com/results?search_query=x&sp=")]
    public void Bad_search_link_is_rejected(string url)
    {
        Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));
    }

    [Fact]
    public void Too_long_sp_is_rejected()
    {
        var sp = new string('A', 101);

        Assert.Throws<ArgumentException>(() => PastedUrl.Parse($"https://www.youtube.com/results?search_query=x&sp={sp}"));
    }

    [Theory]
    [InlineData($"youtube.com/playlist?list={PlaylistId}&si=abc")]
    [InlineData($"https://www.youtube.com/playlist?list={PlaylistId}")]
    [InlineData($"http://m.youtube.com/playlist/?list={PlaylistId}#top")]
    public void Playlist_link_gives_its_id(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal(PastedUrl.Playlist, link.Kind);
        Assert.Equal(PlaylistId, link.Id);
        Assert.Equal(PlaylistCommand.Build(PlaylistId, 20, ""), link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/playlist")]
    [InlineData("https://www.youtube.com/playlist?list=PL%27x")]
    public void Bad_playlist_link_is_rejected(string url)
    {
        Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));
    }

    [Theory]
    [InlineData($"https://m.youtube.com/channel/{ChannelId}")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/videos")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/featured")]
    public void Channel_link_gives_its_id(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal(PastedUrl.Channel, link.Kind);
        Assert.Equal(ChannelId, link.Id);
        Assert.Null(link.Phrase);
        Assert.Equal(ChannelCommand.Build(ChannelId, 20, ""), link.Build(20, ""));
    }

    [Fact]
    public void Channel_search_link_gives_its_id_and_phrase()
    {
        var link = PastedUrl.Parse($"https://www.youtube.com/channel/{ChannelId}/search?query=christmas");

        Assert.Equal(PastedUrl.Channel, link.Kind);
        Assert.Equal(ChannelId, link.Id);
        Assert.Equal("christmas", link.Phrase);
        Assert.Equal(ChannelCommand.Build(ChannelId, 20, "", "christmas"), link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/channel/UCx")]
    [InlineData("https://www.youtube.com/channel/")]
    public void Bad_channel_link_is_rejected(string url)
    {
        Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData($"https://www.youtube.com/watch?v=dQw4w9WgXcQ&list={PlaylistId}")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/@lofigirl")]
    [InlineData("https://www.youtube.com/c/x")]
    [InlineData("https://www.youtube.com/user/x")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/shorts")]
    [InlineData("https://www.youtube.com/playlist?list=RDdQw4w9WgXcQ")]
    [InlineData("https://music.youtube.com/playlist?list=OLAK5uy_x")]
    public void Later_forms_are_rejected_as_not_yet(string url)
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));

        Assert.Contains("not supported yet", error.Message);
    }

    [Theory]
    [InlineData("https://evil.net/results?search_query=x")]
    [InlineData("https://youtube.com.evil.net/results?search_query=x")]
    [InlineData("https://youtube.com@evil.net/results?search_query=x")]
    [InlineData("https://www.youtube.com:8080/results?search_query=x")]
    [InlineData("ftp://youtube.com/results?search_query=x")]
    [InlineData("file:///etc/passwd")]
    [InlineData("not a url")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Foreign_links_are_rejected(string? url)
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));

        Assert.Contains("not a YouTube link", error.Message);
    }
}
