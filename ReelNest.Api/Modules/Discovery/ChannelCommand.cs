using System.Text.RegularExpressions;
using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Discovery
{
    /// <summary>Builds the <c>yt-dlp</c> command line that lists the videos tab of one channel.</summary>
    internal static partial class ChannelCommand
    {
        /// <summary>The browser sends an id, never a URL or handle (R17); the URL is built here.</summary>
        public static string Build(string channelId, int count, string commonArgs, string? phrase = null)
        {
            CheckId(channelId);
            return BuildTab(channelId, null, count, commonArgs, phrase);
        }

        /// <summary>
        /// One tab (videos when null) or the channel search of a channel known by its id, handle,
        /// <c>c/</c> or <c>user/</c> name. The caller has checked it (R17, R19).
        /// </summary>
        public static string BuildTab(string channel, string? tab, int count, string commonArgs, string? phrase = null)
        {
            var home = $"https://www.youtube.com/{UrlPath(channel)}";

            // A blank phrase lists a tab, never an empty channel search (R18).
            if (string.IsNullOrWhiteSpace(phrase))
            {
                var listed = YtDlpArgs.ShellQuote($"{home}/{tab ?? "videos"}");
                return SearchCommand.Flat(commonArgs, $"--playlist-end {SearchCommand.Cap(count)} {listed}");
            }

            // A channel search mixes in playlists that --playlist-end would count but the parser drops,
            // so the caller stops yt-dlp once count videos are listed (SearchResults.IsFull).
            var search = YtDlpArgs.ShellQuote($"{home}/search?query={Uri.EscapeDataString(phrase.Trim())}");
            return SearchCommand.Flat(commonArgs, search);
        }

        /// <summary>
        /// Collects the videos of the listing <see cref="BuildTab"/> builds. Only a channel search is stopped at the count:
        /// a tab ends by itself, and stopping it then can damage the cookie file it is saving.
        /// </summary>
        public static SearchResults Results(int count, string? phrase) =>
            new(limit: string.IsNullOrWhiteSpace(phrase) ? null : SearchCommand.Cap(count));

        /// <summary>Each part encoded; a handle's @ and the slash after <c>c</c> or <c>user</c> stay.</summary>
        private static string UrlPath(string channel) =>
            channel.StartsWith("UC", StringComparison.Ordinal)
                ? $"channel/{channel}"
                : string.Join('/', channel.Split('/').Select(part => Uri.EscapeDataString(part).Replace("%40", "@")));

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
