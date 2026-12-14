using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery;

/// <summary>One channel found by a channel search, as the API returns it.</summary>
public class ChannelResult : ITabResult
{
    public required string Id { get; set; }

    /// <summary>The channel's name.</summary>
    public required string Title { get; set; }

    /// <summary><c>@name</c>; missing for "- Topic" channels.</summary>
    public string? Handle { get; set; }

    /// <summary>Missing for some channels.</summary>
    public long? Followers { get; set; }

    public bool Verified { get; set; }
    public string? Description { get; set; }

    /// <summary>The smallest avatar.</summary>
    public string? Thumbnail { get; set; }

    public string? WebpageUrl { get; set; }
}
