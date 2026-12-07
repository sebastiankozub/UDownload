namespace UtubeRest.Service
{
    /// <summary>Builds the <c>yt-dlp</c> command line of one search.</summary>
    internal static class SearchCommand
    {
        public const int MaxCount = 600;

        /// <summary>A count outside 1..<see cref="MaxCount"/> asks for the maximum.</summary>
        public static string Build(string query, int count, string commonArgs)
        {
            if (count <= 0 || count > MaxCount)
            {
                count = MaxCount;
            }

            var searchArg = YtService.ShellQuote($"ytsearch{count}:{query}");

            return $"yt-dlp --js-runtime node {commonArgs} --flat-playlist --lazy-playlist --extractor-args youtubetab:approximate_date --dump-json {searchArg}";
        }
    }
}
