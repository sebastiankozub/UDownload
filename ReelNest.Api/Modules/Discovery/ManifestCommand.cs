using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Discovery
{
    /// <summary>Builds the <c>yt-dlp</c> command line that reads the manifest of one video.</summary>
    internal static class ManifestCommand
    {
        public static string Build(string url, string commonArgs) =>
            $"yt-dlp --js-runtime node {commonArgs} --no-progress --no-warnings --no-playlist --dump-json {YtDlpArgs.ShellQuote(url)}";
    }
}
