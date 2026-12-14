using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Discovery
{
    /// <summary>Builds the <c>yt-dlp</c> command line of one search.</summary>
    internal static class SearchCommand
    {
        public const int MaxCount = 10000;

        /// <summary>YouTube's <c>sp</c> value for "type: playlist".</summary>
        private const string PlaylistsOnly = "EgIQAw%3D%3D";

        /// <summary>YouTube's <c>sp</c> value for "type: channel".</summary>
        private const string ChannelsOnly = "EgIQAg%3D%3D";

        /// <summary>A count outside 1..<see cref="MaxCount"/> asks for the maximum.</summary>
        public static string Build(string query, int count, string commonArgs, SourceFilter? source = null)
        {
            count = Cap(count);

            // ytsearch cannot carry source filters, the results page can.
            var searchArg = source?.Sp is { } sp
                ? ResultsPage(query, count, sp)
                : YtDlpArgs.ShellQuote($"ytsearch{count}:{query}");

            return Flat(commonArgs, searchArg);
        }

        /// <summary>A search for playlists only (R16).</summary>
        public static string BuildPlaylistSearch(string query, int count, string commonArgs) =>
            Flat(commonArgs, ResultsPage(query, Cap(count), PlaylistsOnly));

        /// <summary>A search for channels only (R16).</summary>
        public static string BuildChannelSearch(string query, int count, string commonArgs) =>
            Flat(commonArgs, ResultsPage(query, Cap(count), ChannelsOnly));

        /// <summary>
        /// A pasted search link with YouTube's own <c>sp</c> (raw base64, checked by <see cref="PastedUrl"/>, R19).
        /// No <c>--playlist-end</c>: the <c>sp</c> may mix in playlists or channels it would count, so the caller stops at count.
        /// </summary>
        public static string BuildPasted(string query, string sp, string commonArgs) =>
            Flat(commonArgs, YtDlpArgs.ShellQuote(
                $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(query)}&sp={Uri.EscapeDataString(sp)}"));

        /// <summary>The flat, lazy listing every search and playlist uses.</summary>
        internal static string Flat(string commonArgs, string target) =>
            $"yt-dlp --js-runtime node {commonArgs} --flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date --dump-json {target}";

        /// <summary>A count outside 1..<see cref="MaxCount"/> asks for the maximum.</summary>
        internal static int Cap(int count) => count <= 0 || count > MaxCount ? MaxCount : count;

        private static string ResultsPage(string query, int count, string sp) =>
            $"--playlist-end {count} {YtDlpArgs.ShellQuote($"https://www.youtube.com/results?search_query={Uri.EscapeDataString(query)}&sp={sp}")}";
    }
}
