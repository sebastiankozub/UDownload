using ReelNest.Api.YtDlp;

namespace ReelNest.Api.Acquisition
{
    /// <summary>Builds the <c>yt-dlp</c> command line that downloads one format selection.</summary>
    /// <remarks><c>--newline</c> prints each progress update as its own line, so the log can follow it (R94).</remarks>
    internal static class DownloadCommand
    {
        public static string Build(string url, string formatSelector, string outputTemplate, string downloadArgs) =>
            $"yt-dlp --js-runtime node {downloadArgs} --newline -f {YtDlpArgs.ShellQuote(formatSelector)} -o {YtDlpArgs.ShellQuote(outputTemplate)} {YtDlpArgs.ShellQuote(url)}".Trim();
    }
}
