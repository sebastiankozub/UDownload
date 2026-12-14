using ReelNest.Api.Acquisition.Contracts;

namespace ReelNest.Api.Tests.Acquisition;

public class FolderKindTests
{
    [Theory]
    [InlineData("dQw4w9WgXcQ/audio/medium-aac-140/Song.[dQw4w9WgXcQ].m4a", "audio")]
    [InlineData("dQw4w9WgXcQ/merge/1080p-137+medium-251/Song.[dQw4w9WgXcQ].mkv", "merge")]
    [InlineData("dQw4w9WgXcQ/video/1080p-137/Song.[dQw4w9WgXcQ].mp4", "video")]
    // The older Title-[id] folders have the same layout.
    [InlineData("Song [dQw4w9WgXcQ]/merge/1080p-25fps-h264+medium-aac/Song.[dQw4w9WgXcQ].mp4", "merge")]
    public void FromPath_InAKindFolder_IsThatKind(string path, string kind)
    {
        Assert.Equal(kind, FolderKind.FromPath(path));
    }

    [Theory]
    [InlineData("Song [dQw4w9WgXcQ].webm")]
    [InlineData("own/notes/Song.mp4")]
    [InlineData("audio/Song.mp3")]
    [InlineData("dQw4w9WgXcQ/other/q/Song.mp4")]
    [InlineData("deeper/dQw4w9WgXcQ/audio/q/Song.m4a")]
    public void FromPath_AnywhereElse_IsNone(string path)
    {
        Assert.Equal("", FolderKind.FromPath(path));
    }
}
