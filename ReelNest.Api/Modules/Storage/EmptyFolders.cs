namespace ReelNest.Api.Storage;

/// <summary>Removes the empty folders below the downloads folder (R39).</summary>
public static class EmptyFolders
{
    /// <summary>The number of folders removed; the downloads folder itself always stays.</summary>
    public static int Remove(string downloadsRoot) => Clean(new DirectoryInfo(downloadsRoot)).Removed;

    /// <summary>Removes the empty folders below <paramref name="folder"/> and says whether it is empty now.</summary>
    private static (int Removed, bool Empty) Clean(DirectoryInfo folder)
    {
        if (!TryList(folder, out var entries))
        {
            return (0, false);
        }

        var removed = 0;
        var empty = true;

        foreach (var entry in entries)
        {
            // A link may lead out of the downloads folder: never entered, never removed.
            if (entry is DirectoryInfo { LinkTarget: null } child)
            {
                var below = Clean(child);
                removed += below.Removed;
                if (below.Empty && TryDelete(child))
                {
                    removed++;
                    continue;
                }
            }

            empty = false;
        }

        return (removed, empty);
    }

    /// <summary>What is in a folder; false when it cannot be read or is gone meanwhile, so it is kept.</summary>
    private static bool TryList(DirectoryInfo folder, out List<FileSystemInfo> entries)
    {
        try
        {
            entries = folder.EnumerateFileSystemInfos().ToList();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            entries = [];
            return false;
        }
    }

    /// <summary>Deletes an empty folder; false when a file appeared in it meanwhile (a download starting) or it may not be deleted.</summary>
    private static bool TryDelete(DirectoryInfo folder)
    {
        try
        {
            folder.Delete(recursive: false);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
