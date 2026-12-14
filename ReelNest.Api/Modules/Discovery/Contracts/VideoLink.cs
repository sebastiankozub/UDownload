using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace ReelNest.Api.Discovery.Contracts
{
    /// <summary>
    /// One video, given as its id or a YouTube link to it. <c>yt-dlp</c> only ever gets the watch URL
    /// rebuilt from the checked id (R20).
    /// </summary>
    internal static partial class VideoLink
    {
        /// <summary>Throws <see cref="ArgumentException"/> for anything but a video id or a YouTube video link.</summary>
        public static string ParseId(string? text)
        {
            var value = text?.Trim() ?? "";
            var id = VideoId().IsMatch(value) ? value : IdInLink(value);

            return id is not null && VideoId().IsMatch(id)
                ? id
                : throw new ArgumentException("Give a video id or a YouTube video link (https://www.youtube.com/watch?v=...).");
        }

        public static string WatchUrl(string? text) => $"https://www.youtube.com/watch?v={ParseId(text)}";

        private static string? IdInLink(string link)
        {
            if (PastedUrl.ReadWebAddress(link) is not { } uri)
            {
                return null;
            }

            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                return segments is [var shortId] ? shortId : null;
            }

            if (!PastedUrl.IsYouTubeHost(uri.Host) && !uri.Host.Equals("music.youtube.com", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return segments switch
            {
                ["watch"] => QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var values) ? values[0] : null,
                // YouTube's playlist and channel live embeds: 11 characters long, but not videos.
                ["embed", "videoseries" or "live_stream"] => null,
                ["shorts" or "live" or "embed", var id] => id,
                _ => null,
            };
        }

        [GeneratedRegex(@"^[A-Za-z0-9_-]{11}\z", RegexOptions.CultureInvariant)]
        private static partial Regex VideoId();
    }
}
