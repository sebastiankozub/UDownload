using System.Text.RegularExpressions;
using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Discovery
{
    /// <summary>Builds the <c>yt-dlp</c> command line that lists the videos of one playlist.</summary>
    internal static partial class PlaylistCommand
    {
        /// <summary>The browser sends an id, never a URL (R15); the URL is built here.</summary>
        public static string Build(string playlistId, int count, string commonArgs)
        {
            CheckId(playlistId);

            var url = YtDlpArgs.ShellQuote($"https://www.youtube.com/playlist?list={playlistId}");
            return SearchCommand.Flat(commonArgs, $"--playlist-end {SearchCommand.Cap(count)} {url}");
        }

        /// <summary>Throws for anything but letters, digits, - and _ (R15).</summary>
        public static void CheckId(string? playlistId)
        {
            if (playlistId is null || !PlaylistId().IsMatch(playlistId))
            {
                throw new ArgumentException("A playlist id has only letters, digits, - and _.");
            }
        }

        [GeneratedRegex(@"^[A-Za-z0-9_-]+\z", RegexOptions.CultureInvariant)]
        private static partial Regex PlaylistId();
    }
}
