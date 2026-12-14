using ReelNest.Api.Profiles;

namespace ReelNest.Api.Tests.Profiles;

/// <summary>R83: profile defaults take only named values.</summary>
public sealed class ProfileDefaultsParseTests
{
    [Theory]
    [InlineData("audio", 144, "mp4")]
    [InlineData("video", 2160, "webm")]
    [InlineData("merge", 1080, null)]
    [InlineData(null, null, null)]
    public void NamedValues_AreAccepted(string? kind, int? height, string? container)
    {
        Assert.Equal(new ProfileDefaults(kind, height, container), ProfileDefaults.Parse(kind, height, container));
    }

    [Fact]
    public void Words_AreReadInAnyCase()
    {
        Assert.Equal(new ProfileDefaults("merge", 720, "mp4"), ProfileDefaults.Parse("Merge", 720, "MP4"));
    }

    [Theory]
    [InlineData("both", null, null, ProfileRefusal.InvalidDownloadKind)]
    [InlineData("", null, null, ProfileRefusal.InvalidDownloadKind)]
    [InlineData(null, 700, null, ProfileRefusal.InvalidMaxHeight)]
    [InlineData(null, 0, null, ProfileRefusal.InvalidMaxHeight)]
    [InlineData(null, 4320, null, ProfileRefusal.InvalidMaxHeight)]
    [InlineData(null, null, "avi", ProfileRefusal.InvalidContainer)]
    [InlineData(null, null, "m4a", ProfileRefusal.InvalidContainer)]
    public void OtherValues_AreRefused(string? kind, int? height, string? container, ProfileRefusal reason)
    {
        var refused = Assert.Throws<ProfileRefused>(() => ProfileDefaults.Parse(kind, height, container));

        Assert.Equal(reason, refused.Reason);
    }
}
