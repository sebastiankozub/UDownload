using System.Text.RegularExpressions;

namespace UtubeRest.Service
{
    /// <summary>Builds the <c>yt-dlp</c> command line that lists the videos tab of one channel.</summary>
    internal static partial class ChannelCommand
    {
        /// <summary>The browser sends an id, never a URL or handle (R17); the URL is built here.</summary>
        public static string Build(string channelId, int count, string commonArgs, string? phrase = null)
        {
            CheckId(channelId);

            // A blank phrase lists the videos tab, never an empty channel search (R18).
            var tab = string.IsNullOrWhiteSpace(phrase)
                ? "videos"
                : $"search?query={Uri.EscapeDataString(phrase.Trim())}";
            var url = YtService.ShellQuote($"https://www.youtube.com/channel/{channelId}/{tab}");
            return SearchCommand.Flat(commonArgs, $"--playlist-end {SearchCommand.Cap(count)} {url}");
        }

        /// <summary>Throws for anything but <c>UC</c> and 22 letters, digits, - or _ (R17).</summary>
        public static void CheckId(string? channelId)
        {
            if (channelId is null || !ChannelId().IsMatch(channelId))
            {
                throw new ArgumentException("A channel id is UC and 22 letters, digits, - or _.");
            }
        }

        [GeneratedRegex(@"^UC[A-Za-z0-9_-]{22}\z", RegexOptions.CultureInvariant)]
        private static partial Regex ChannelId();
    }
}
