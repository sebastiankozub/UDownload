using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Tests.Discovery;

public class VideoLinkTests
{
    private const string Id = "dQw4w9WgXcQ";

    [Theory]
    [InlineData(Id)]
    [InlineData($"  {Id} ")]
    [InlineData($"https://www.youtube.com/watch?v={Id}")]
    [InlineData($"http://youtube.com/watch?v={Id}&t=42s")]
    [InlineData($"m.youtube.com/watch?v={Id}&list=PLabc")]
    [InlineData($"https://music.youtube.com/watch?v={Id}")]
    [InlineData($"https://youtu.be/{Id}?si=abc")]
    [InlineData($"youtu.be/{Id}")]
    [InlineData($"https://www.youtube.com/shorts/{Id}")]
    [InlineData($"https://www.youtube.com/live/{Id}")]
    [InlineData($"https://www.youtube.com/embed/{Id}")]
    public void Id_or_video_link_gives_the_watch_url(string text)
    {
        Assert.Equal(Id, VideoLink.ParseId(text));
        Assert.Equal($"https://www.youtube.com/watch?v={Id}", VideoLink.WatchUrl(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tooShort")]
    [InlineData("dQw4w9WgXcQx")]
    [InlineData("x';rm -rf /")]
    [InlineData($"https://evil.net/?youtube.com")]
    [InlineData($"https://evil.net/watch?v={Id}")]
    [InlineData($"https://youtube.com.evil.net/watch?v={Id}")]
    [InlineData($"https://youtube.com@evil.net/watch?v={Id}")]
    [InlineData($"https://youtu.be:8080/{Id}")]
    [InlineData($"ftp://youtube.com/watch?v={Id}")]
    [InlineData("https://www.youtube.com/watch")]
    [InlineData("https://www.youtube.com/watch?v=$(reboot)")]
    [InlineData("https://www.youtube.com/playlist?list=PLabc")]
    [InlineData("https://youtu.be/")]
    [InlineData("https://www.youtube.com/embed/videoseries?list=PLabc")]
    [InlineData("https://www.youtube.com/embed/live_stream?channel=UCSJ4gkVC6NrvII8umztf0Ow")]
    public void Anything_else_is_rejected(string? text)
    {
        Assert.Throws<ArgumentException>(() => VideoLink.WatchUrl(text));
    }
}
