using ReelNest.Api.Storage;

namespace ReelNest.Api.Tests.Storage;

/// <summary>Each top-level folder of the downloads folder with the size of every file below it (R93).</summary>
public sealed class FolderSizesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "udl-sizes-" + Guid.NewGuid().ToString("N"));

    public FolderSizesTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>The downloads folder of example 5: info, media and hidden files in video folders, an empty one, a loose file.</summary>
    internal static void AddExampleFiles(string root)
    {
        AddFile(root, 10, "abc", "description.md");
        AddFile(root, 100, "abc", "merge", "720p-22", "a.mp4");
        AddFile(root, 5, "abc", "merge", "720p-22", ".a.part");
        AddFile(root, 30, "def", "audio", "medium-140", "d.m4a");
        Directory.CreateDirectory(Path.Combine(root, "empty", "audio"));
        AddFile(root, 7, "loose.mp4");
    }

    private static void AddFile(string root, int bytes, params string[] parts)
    {
        var path = Path.Combine([root, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
    }

    [Fact]
    public void EachTopFolder_CountsEveryFileBelowIt()
    {
        AddExampleFiles(_root);

        var sizes = FolderSizes.Read(_root);

        Assert.Equal(
            [new FolderSize("abc", 115), new FolderSize("def", 30), new FolderSize("empty", 0)],
            sizes.OrderBy(size => size.Name, StringComparer.Ordinal));
    }

    /// <summary>yt-dlp deletes `.part` and temp files while it downloads: one gone after the listing counts 0, it does not fail the read.</summary>
    [Fact]
    public void AFileThatVanished_IsNotCounted()
    {
        AddFile(_root, 5, "abc", "a.mp4.part");
        var file = new FileInfo(Path.Combine(_root, "abc", "a.mp4.part"));
        File.Delete(file.FullName);

        Assert.Equal(0, FolderSizes.SizeOf(file));
    }
}
