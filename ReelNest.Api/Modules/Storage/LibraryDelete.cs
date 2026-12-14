namespace ReelNest.Api.Storage;

/// <summary>Removes one library item, never a folder (R30).</summary>
public static class LibraryDelete
{
    /// <summary>False when there is no file at that path.</summary>
    public static bool Delete(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }
}
