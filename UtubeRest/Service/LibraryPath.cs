namespace UtubeRest.Service;

/// <summary>Turns the path of a library item, as the browser sends it, into a file path.</summary>
public static class LibraryPath
{
    /// <summary>The full path, or null when it is not inside the download root (R2).</summary>
    public static string? Resolve(string root, string relativePath)
    {
        var inside = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(inside, relativePath));

        return full.Length > inside.Length && full.StartsWith(inside, StringComparison.Ordinal) ? full : null;
    }
}
