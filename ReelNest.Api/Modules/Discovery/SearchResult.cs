using ReelNest.Api.Discovery.Contracts;

namespace ReelNest.Api.Discovery;

/// <summary>One video found by a search, as the API returns it.</summary>
public class SearchResult
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public int? Duration { get; set; }
    public string? Uploader { get; set; }
    public string? Channel { get; set; }
    public string? ChannelUrl { get; set; }
    public bool ChannelVerified { get; set; }
    public long? ViewCount { get; set; }
    public string? WebpageUrl { get; set; }
    public string? Thumbnail { get; set; }
    public DateOnly? UploadDate { get; set; }

    /// <summary>True when <see cref="UploadDate"/> is derived from "2 years ago".</summary>
    public bool DateIsApproximate { get; set; }

    public string? LiveStatus { get; set; }
    public string? Description { get; set; }
}
