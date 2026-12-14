using ReelNest.Api.Discovery;

namespace ReelNest.Api.Tests.Discovery;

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
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("youtube.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=42s")]
    public void Watch_link_gives_its_video_id(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal("video", link.Kind);
        Assert.Equal("dQw4w9WgXcQ", link.Id);
    }

    [Theory]
    [InlineData("youtu.be/dQw4w9WgXcQ?si=abc")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ")]
    public void Short_forms_give_the_video_id(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal("video", link.Kind);
        Assert.Equal("dQw4w9WgXcQ", link.Id);
    }

    [Theory]
    [InlineData($"https://www.youtube.com/watch?v=dQw4w9WgXcQ&list={PlaylistId}")]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ&list=RDdQw4w9WgXcQ")]
    public void Watch_link_with_a_list_opens_the_video(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal("video", link.Kind);
        Assert.Equal("dQw4w9WgXcQ", link.Id);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch")]
    [InlineData("https://youtu.be/")]
    [InlineData("https://youtu.be/tooShort")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQx")]
    [InlineData("https://www.youtube.com/watch?v=x';rm -rf")]
    public void Bad_video_link_is_rejected(string url)
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));

        Assert.Contains("needs a video id", error.Message);
    }

    [Theory]
    [InlineData("youtube.com/@lofigirl")]
    [InlineData("https://www.youtube.com/@lofigirl/")]
    [InlineData("https://www.youtube.com/@lofigirl/videos")]
    [InlineData("https://m.youtube.com/@lofigirl/featured")]
    [InlineData("https://www.youtube.com/@lofigirl?si=abc")]
    public void Handle_link_lists_the_videos_tab(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal(PastedUrl.Channel, link.Kind);
        Assert.Equal("@lofigirl", link.Id);
        Assert.EndsWith("--playlist-end 20 'https://www.youtube.com/@lofigirl/videos'", link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/c/LofiGirl", "c/LofiGirl")]
    [InlineData("https://www.youtube.com/user/GoogleDevelopers/videos", "user/GoogleDevelopers")]
    public void Custom_and_user_links_list_the_videos_tab(string url, string channel)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal(PastedUrl.Channel, link.Kind);
        Assert.Equal(channel, link.Id);
        Assert.EndsWith($"'https://www.youtube.com/{channel}/videos'", link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/@ハイサイ")]
    [InlineData("https://www.youtube.com/@%E3%83%8F%E3%82%A4%E3%82%B5%E3%82%A4")]
    public void Handle_in_any_script_is_encoded(string url)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal("@ハイサイ", link.Id);
        Assert.EndsWith("'https://www.youtube.com/@%E3%83%8F%E3%82%A4%E3%82%B5%E3%82%A4/videos'", link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/@lofigirl/shorts", "shorts", "https://www.youtube.com/@lofigirl/shorts")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/streams", "streams", $"https://www.youtube.com/channel/{ChannelId}/streams")]
    public void Shorts_and_live_tabs_are_listed(string url, string tab, string listed)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal(tab, link.Tab);
        Assert.EndsWith($"--playlist-end 20 '{listed}'", link.Build(20, ""));
    }

    [Theory]
    [InlineData("https://www.youtube.com/@lofigirl/search?query=christmas", "christmas")]
    [InlineData("https://www.youtube.com/@lofigirl/search?query=+", null)]
    public void Handle_search_link_gives_its_phrase(string url, string? phrase)
    {
        var link = PastedUrl.Parse(url);

        Assert.Equal("@lofigirl", link.Id);
        Assert.Equal(phrase, link.Phrase);
        var command = link.Build(20, "");
        if (phrase is null)
        {
            Assert.EndsWith("'https://www.youtube.com/@lofigirl/videos'", command);
        }
        else
        {
            Assert.DoesNotContain("--playlist-end", command);
            Assert.EndsWith("'https://www.youtube.com/@lofigirl/search?query=christmas'", command);
        }
    }

    [Theory]
    [InlineData("https://www.youtube.com/@")]
    [InlineData("https://www.youtube.com/@...")]
    [InlineData("https://www.youtube.com/@x%2Fy")]
    [InlineData("https://www.youtube.com/@x%27%3Brm")]
    [InlineData("https://www.youtube.com/@x@y")]
    [InlineData("https://www.youtube.com/c")]
    [InlineData("https://www.youtube.com/user/")]
    [InlineData("https://www.youtube.com/c/%20")]
    public void Bad_channel_name_is_rejected(string url)
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));

        Assert.Contains("channel name", error.Message);
    }

    [Fact]
    public void Too_long_channel_name_is_rejected()
    {
        var url = $"https://www.youtube.com/@{new string('a', 101)}";

        Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));
        Assert.Equal(PastedUrl.Channel, PastedUrl.Parse(url[..^1]).Kind);
    }

    [Theory]
    [InlineData($"https://www.youtube.com/playlist?list={PlaylistId}", false)]
    [InlineData("https://www.youtube.com/results?search_query=x", false)]
    [InlineData("https://www.youtube.com/@lofigirl", false)]
    [InlineData("https://www.youtube.com/@lofigirl/shorts", false)]
    [InlineData("https://www.youtube.com/results?search_query=x&sp=EgIIAw%3D%3D", true)]
    [InlineData("https://www.youtube.com/@lofigirl/search?query=x", true)]
    public void Only_a_listing_without_its_own_end_is_stopped_at_the_count(string url, bool stopped)
    {
        var results = PastedUrl.Parse(url).Results(1);

        results.Accept("""{"ie_key": "Youtube", "id": "a1", "title": "One", "duration": 60}""");

        Assert.Equal(stopped, results.IsFull);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    [InlineData("christmas", true)]
    public void Channel_panel_is_stopped_at_the_count_only_when_searching(string? phrase, bool stopped)
    {
        var results = ChannelCommand.Results(1, phrase);

        results.Accept("""{"ie_key": "Youtube", "id": "a1", "title": "One"}""");

        Assert.Equal(stopped, results.IsFull);
    }

    [Fact]
    public void Search_link_for_shorts_is_rejected()
    {
        var error = Assert.Throws<ArgumentException>(
            () => PastedUrl.Parse("https://www.youtube.com/results?search_query=x&sp=EgIQCQ%253D%253D"));

        Assert.Contains("not supported yet", error.Message);
    }

    [Theory]
    [InlineData("https://www.youtube.com/playlist?list=RDdQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/@lofigirl/playlists")]
    [InlineData("https://www.youtube.com/@lofigirl/releases")]
    [InlineData("https://www.youtube.com/@lofigirl/community")]
    [InlineData($"https://www.youtube.com/channel/{ChannelId}/playlists")]
    [InlineData("https://www.youtube.com/lofigirl")]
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
    [InlineData("https://youtu.be.evil.net/dQw4w9WgXcQ")]
    [InlineData("https://youtu.be@evil.net/dQw4w9WgXcQ")]
    [InlineData("https://youtu.be:8080/dQw4w9WgXcQ")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Foreign_links_are_rejected(string? url)
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse(url));

        Assert.Contains("not a YouTube link", error.Message);
    }

    [Theory]
    [InlineData("EgIQAw%253D%253D")] // type: playlist
    [InlineData("EgIQAg%253D%253D")] // type: channel
    [InlineData("CAMSBAgFEAM%253D")] // by views, this year, type: playlist
    public void Search_link_for_playlists_or_channels_is_rejected(string sp)
    {
        var error = Assert.Throws<ArgumentException>(
            () => PastedUrl.Parse($"https://www.youtube.com/results?search_query=x&sp={sp}"));

        Assert.Contains("not supported yet", error.Message);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("EgIQ")] // cut off inside the filters
    public void Sp_that_cannot_be_read_is_rejected(string sp)
    {
        Assert.Throws<ArgumentException>(() => PastedUrl.Parse($"https://www.youtube.com/results?search_query=x&sp={sp}"));
    }

    [Theory]
    [InlineData("EgIYAg%253D%253D", false)] // over 20 minutes
    [InlineData("EgIIAw%253D%253D", true)] // this week
    public void Length_filter_lists_no_video_without_duration(string sp, bool listed)
    {
        var link = PastedUrl.Parse($"https://www.youtube.com/results?search_query=x&sp={sp}");

        var video = link.Results(20).Accept("""{"ie_key": "Youtube", "id": "a1", "title": "Live now"}""");

        Assert.Equal(listed, video is not null);
    }

    [Fact]
    public void Playlist_link_without_list_says_what_is_missing()
    {
        var error = Assert.Throws<ArgumentException>(() => PastedUrl.Parse("https://www.youtube.com/playlist"));

        Assert.Contains("list=", error.Message);
    }

    [Fact]
    public void Link_without_scheme_may_have_one_in_its_query()
    {
        var link = PastedUrl.Parse("youtube.com/results?search_query=rtmp://");

        Assert.Equal("rtmp://", link.Query);
    }
}
