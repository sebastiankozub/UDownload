using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery;

/// <summary>One playlist found by a playlist search, as the API returns it.</summary>
public class PlaylistResult : ITabResult
{
    public required string Id { get; set; }
    public required string Title { get; set; }

    /// <summary>Missing for some playlists.</summary>
    public string? Channel { get; set; }

    public string? ChannelUrl { get; set; }
    public string? Thumbnail { get; set; }
    public string? WebpageUrl { get; set; }
}
