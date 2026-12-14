namespace ReelNest.Api.Acquisition.Contracts;

/// <summary>The info files of a video folder (R33).</summary>
internal static class InfoFiles
{
    public const string DescriptionName = "description.md";
    public const string ManifestName = "manifest.json";

    /// <summary>Whether a path under the downloads folder is an info file, which is no library item (R34).</summary>
    public static bool IsInfoFile(string relativePath) =>
        relativePath.Split('/') is [_, DescriptionName or ManifestName];

    public static string Description(string title, string? description) =>
        string.IsNullOrEmpty(description) ? $"# {title}" : $"# {title}\n\n{description}";

    public static async Task WriteAsync(string videoFolder, string title, string? description, string rawManifest)
    {
        await File.WriteAllTextAsync(Path.Combine(videoFolder, DescriptionName), Description(title, description));
        await File.WriteAllTextAsync(Path.Combine(videoFolder, ManifestName), rawManifest);
    }
}
