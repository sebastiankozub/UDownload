using ReelNest.Api.Storage;

namespace ReelNest.Api.Tests.Storage;

public sealed class LibraryDeleteTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "udl-library-" + Guid.NewGuid().ToString("N"));

    public LibraryDeleteTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string AddFile(params string[] parts)
    {
        var path = Path.Combine([_root, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    [Fact]
    public void RemovesOnlyThatFile_AndKeepsTheFolders()
    {
        var audio = AddFile("V [id]", "audio", "q", "f.m4a");
        var merge = AddFile("V [id]", "merge", "q", "f.mp4");

        Assert.True(LibraryDelete.Delete(audio));

        Assert.False(File.Exists(audio));
        Assert.True(Directory.Exists(Path.GetDirectoryName(audio)));
        Assert.True(File.Exists(merge));
    }

    [Theory]
    [InlineData("V/missing.mp4")]
    [InlineData("missing/missing.mp4")]
    [InlineData("V")]
    public void SaysNotFound_AndRemovesNothing(string path)
    {
        var file = AddFile("V", "f.mp4");

        Assert.False(LibraryDelete.Delete(Path.Combine(_root, path)));

        Assert.True(File.Exists(file));
    }
}
