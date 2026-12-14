namespace ReelNest.Api.Discovery
{
    /// <summary>What one search looks for: videos, playlists or channels.</summary>
    public sealed class SearchKind
    {
        public bool IsPlaylist { get; private init; }
        public bool IsChannel { get; private init; }

        public static SearchKind Create(string? type) =>
            (string.IsNullOrWhiteSpace(type) ? "video" : type.Trim().ToLowerInvariant()) switch
            {
                "video" => new(),
                "playlist" => new() { IsPlaylist = true },
                "channel" => new() { IsChannel = true },
                var other => throw new ArgumentException($"Unknown type: {other}."),
            };

        /// <summary>A playlist or channel search takes no source filter, duration or views filter (R16).</summary>
        public void CheckAgainst(SearchFilter filter, SourceFilter source)
        {
            if ((IsPlaylist || IsChannel) && (source.Sp is not null || filter.HasDuration || filter.HasViews))
            {
                throw new ArgumentException($"A {(IsPlaylist ? "playlist" : "channel")} search takes only a phrase, a count and a title filter.");
            }
        }
    }
}
