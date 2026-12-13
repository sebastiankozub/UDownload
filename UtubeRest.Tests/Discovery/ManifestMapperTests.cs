using System.Text.Json;
using UtubeRest.Discovery;
using UtubeRest.Discovery.Contracts;

namespace UtubeRest.Tests.Discovery;

public class ManifestMapperTests
{
    private static AvYtManifest Saved() => JsonSerializer.Deserialize<AvYtManifest>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "manifest-formats.json")))!;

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
