using ReelNest.Api.Storage;

namespace ReelNest.Api.Tests.Storage;

public sealed class EmptyFoldersTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "udl-empty-" + Guid.NewGuid().ToString("N"));

    public EmptyFoldersTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string AddFile(params string[] parts)
    {
        var path = Path.Combine([_root, .. parts]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    private string AddFolder(params string[] parts) =>
        Directory.CreateDirectory(Path.Combine([_root, .. parts])).FullName;

    private bool Exists(params string[] parts) => Directory.Exists(Path.Combine([_root, .. parts]));

    [Fact]
    public void VideoWithNoMediaLeft_KeepsItsFolderAndInfoFiles()
    {
        AddFolder("id", "audio", "q");
        var description = AddFile("id", "description.md");
        var manifest = AddFile("id", "manifest.json");

        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(2, removed);
        Assert.False(Exists("id", "audio"));
        Assert.True(Exists("id"));
        Assert.True(File.Exists(description));
        Assert.True(File.Exists(manifest));
    }

    [Fact]
    public void FoldersWithAFileBelowThem_Stay()
    {
        var audio = AddFile("id", "audio", "q", "a.m4a");
        AddFolder("id", "video", "q2");

        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(2, removed);
        Assert.False(Exists("id", "video"));
        Assert.True(File.Exists(audio));
    }

    [Theory]
    [InlineData(".hidden")]
    [InlineData("f.mp4.part")]
    public void AnyFile_KeepsItsFolder(string name)
    {
        var file = AddFile("id", "video", "q", name);

        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(0, removed);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void WhollyEmptyTrees_AreRemoved()
    {
        AddFolder("Title-[old]", "audio", "q");
        AddFolder("failed", "video", "q");

        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(6, removed);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Fact]
    public void TheDownloadsFolder_Stays()
    {
        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(0, removed);
        Assert.True(Directory.Exists(_root));
    }

    [Fact]
    public void AFolderThatCannotBeRead_Stays_AndTheRestIsCleaned()
    {
        var locked = AddFolder("locked");
        AddFolder("locked", "q");
        AddFolder("other", "q");
        using var _ = Unreadable(locked);

        var removed = EmptyFolders.Remove(_root);

        Assert.Equal(2, removed);
        Assert.True(Exists("locked"));
        Assert.False(Exists("other"));
    }

    /// <summary>Takes away the right to list the folder until disposed.</summary>
    private static IDisposable Unreadable(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            var info = new DirectoryInfo(folder);
            var me = System.Security.Principal.WindowsIdentity.GetCurrent().User!;
            var deny = new System.Security.AccessControl.FileSystemAccessRule(
                me, System.Security.AccessControl.FileSystemRights.ListDirectory, System.Security.AccessControl.AccessControlType.Deny);
            var security = info.GetAccessControl();
            security.AddAccessRule(deny);
            info.SetAccessControl(security);
            return new Undo(() =>
            {
                var restored = info.GetAccessControl();
                restored.RemoveAccessRule(deny);
                info.SetAccessControl(restored);
            });
        }

        var mode = File.GetUnixFileMode(folder);
        File.SetUnixFileMode(folder, UnixFileMode.None);
        return new Undo(() => File.SetUnixFileMode(folder, mode));
    }

    private sealed class Undo(Action undo) : IDisposable
    {
        public void Dispose() => undo();
    }

    [Fact]
    public void AFolderThatIsGone_RemovesNothing()
    {
        Assert.Equal(0, EmptyFolders.Remove(Path.Combine(_root, "gone")));
    }

    [Fact]
    public void Links_AreNotFollowed()
    {
        var outside = Directory.CreateDirectory(_root + "-outside");
        var link = Path.Combine(_root, "link");
        try
        {
            var outsideChild = outside.CreateSubdirectory("sub").FullName;
            if (!TryLink(link, outside.FullName))
            {
                return; // This machine can make neither a link nor a junction.
            }

            var removed = EmptyFolders.Remove(_root);

            Assert.Equal(0, removed);
            Assert.True(Directory.Exists(outsideChild));
            Assert.True(Exists("link"));
        }
        finally
        {
            // The link first: a link left without its target cannot be deleted on Windows.
            if (Directory.Exists(link))
            {
                Directory.Delete(link);
            }

            outside.Delete(recursive: true);
        }
    }

    /// <summary>A symbolic link; on Windows without the right to make one, a junction.</summary>
    private static bool TryLink(string path, string target)
    {
        try
        {
            Directory.CreateSymbolicLink(path, target);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }
        }

        using var mklink = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", path, target])
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
            })!;
        mklink.WaitForExit();
        return mklink.ExitCode == 0;
    }
}
