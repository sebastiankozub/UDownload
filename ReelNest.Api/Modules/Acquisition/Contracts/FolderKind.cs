namespace ReelNest.Api.Acquisition.Contracts;

/// <summary>The folder kind of a library item: <c>audio</c>, <c>video</c> or <c>merge</c> (R37).</summary>
internal static class FolderKind
{
    /// <summary>The kind for a path under the downloads folder; empty when the file is not in a kind folder.</summary>
    public static string FromPath(string relativePath) =>
        relativePath.Split('/') is [_, ("audio" or "video" or "merge") and var kind, _, _] ? kind : "";
}
