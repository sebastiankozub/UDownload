namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// What a profile's format picker starts with (USER-6): download kind, maximum height, preferred container.
    /// Named values only, never <c>yt-dlp</c> arguments; each may be unset (R83).
    /// </summary>
    public sealed record ProfileDefaults(string? DownloadKind, int? MaxHeight, string? Container)
    {
        public static readonly ProfileDefaults None = new(null, null, null);

        /// <summary>The words of the folder kind (R37).</summary>
        public static readonly IReadOnlyList<string> DownloadKinds = ["audio", "video", "merge"];

        public static readonly IReadOnlyList<int> MaxHeights = [144, 240, 360, 480, 720, 1080, 1440, 2160];

        /// <summary>Matched on a format's <c>ext</c>, not on <c>yt-dlp</c>'s <c>container</c> (<c>mp4_dash</c>).</summary>
        public static readonly IReadOnlyList<string> Containers = ["mp4", "webm"];

        /// <summary>The defaults in lower case; refuses a value outside the named ones (R83). Null leaves a field unset.</summary>
        public static ProfileDefaults Parse(string? downloadKind, int? maxHeight, string? container) => new(
            Named(downloadKind, DownloadKinds, ProfileRefusal.InvalidDownloadKind, "The download kind is audio, video or merge"),
            maxHeight is null || MaxHeights.Contains(maxHeight.Value)
                ? maxHeight
                : throw new ProfileRefused(ProfileRefusal.InvalidMaxHeight, $"The maximum height is one of {string.Join(", ", MaxHeights)}"),
            Named(container, Containers, ProfileRefusal.InvalidContainer, "The container is mp4 or webm"));

        private static string? Named(string? text, IReadOnlyList<string> words, ProfileRefusal reason, string message)
        {
            if (text is null)
                return null;

            var word = text.Trim().ToLowerInvariant();
            return words.Contains(word) ? word : throw new ProfileRefused(reason, message);
        }
    }
}
