using System.Text.Json;
using ReelNest.Api.Discovery;
using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Tests.Discovery;

public class ManifestMapperTests
{
    private static AvYtManifest Saved(string name = "manifest-formats.json") => JsonSerializer.Deserialize<AvYtManifest>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)))!;

    /// <summary>What the preselection needs (R84): height, <c>ext</c> (not <c>yt-dlp</c>'s <c>mp4_dash</c>) and bitrate as numbers.</summary>
    [Fact]
    public void Streams_carry_height_ext_and_bitrate()
    {
        var manifest = ManifestMapper.Map(Saved("manifest-formats-full.json"));

        var video = manifest.VideoStreams.Single(s => s.FormatId == "136");
        var audio = manifest.AudioStreams.Single(s => s.FormatId == "251");

        Assert.Equal(720, video.Height);
        Assert.Equal("mp4", video.Ext);
        Assert.Equal(386.961, video.BitrateKbps);
        Assert.Equal("webm", audio.Ext);
        Assert.Equal(140.086, audio.BitrateKbps);
    }

    [Fact]
    public void Streams_are_split_into_audio_and_video()
    {
        var manifest = ManifestMapper.Map(Saved());

        var audio = manifest.AudioStreams.Select(s => s.FormatId).ToList();
        var video = manifest.VideoStreams.Select(s => s.FormatId).ToList();

        Assert.Contains("140", audio);
        Assert.Contains("251", audio);
        Assert.Equal(["136"], video);
        Assert.DoesNotContain("18", audio);
        Assert.DoesNotContain("sb0", audio);
    }

    [Fact]
    public void Format_id_with_a_suffix_is_listed()
    {
        var audio = ManifestMapper.Map(Saved()).AudioStreams.Select(s => s.FormatId).ToList();

        Assert.Contains("140", audio);
        Assert.Contains("140-drc", audio);
    }

    [Fact]
    public void Format_without_url_is_not_offered()
    {
        var saved = Saved();
        saved.Formats.Single(f => f.FormatId == "251").Url = null;

        var audio = ManifestMapper.Map(saved).AudioStreams.Select(s => s.FormatId);

        Assert.DoesNotContain("251", audio);
    }
}
