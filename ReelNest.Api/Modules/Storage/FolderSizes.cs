namespace ReelNest.Api.Storage;

/// <summary>The size of each top-level folder of the downloads folder: every file below it, at any depth (R93).</summary>
public static class FolderSizes
{
    /// <summary>Info files and hidden files count too; files directly in <paramref name="root"/> are in no folder.</summary>
    public static IReadOnlyList<FolderSize> Read(string root) =>
        new DirectoryInfo(root)
            .EnumerateDirectories()
            .Select(folder => new FolderSize(
                folder.Name,
                folder.EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
                    .Sum(SizeOf)))
            .OrderBy(size => size.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The file's bytes, or 0 when it is gone: yt-dlp creates and deletes `.part` and temp files while it
    /// downloads, and on Linux the size is read from disk only here, after the listing.
    /// </summary>
    internal static long SizeOf(FileInfo file)
    {
        try
        {
            return file.Length;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return 0;
        }
    }
}

/// <summary>A top-level folder of the downloads folder (a video folder) and the bytes of every file below it (R93).</summary>
public sealed record FolderSize(string Name, long SizeBytes);
