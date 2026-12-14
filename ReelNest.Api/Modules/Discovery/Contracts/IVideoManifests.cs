namespace ReelNest.Api.Discovery.Contracts;

/// <summary>Reads one video's manifest through <c>yt-dlp</c>: Discovery's offer to the other modules (Acquisition builds a download from it).</summary>
public interface IVideoManifests
{
    /// <summary>The manifest of the video at a watch URL; throws when <c>yt-dlp</c> gives none.</summary>
    Task<VideoManifest> ReadAsync(string url);
}

/// <summary>A video's manifest, parsed and as <c>yt-dlp</c> wrote it (saved next to a download, R33).</summary>
public sealed record VideoManifest(AvYtManifest Manifest, string Raw);
