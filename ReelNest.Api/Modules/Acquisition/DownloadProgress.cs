using System.Globalization;
using System.Text.RegularExpressions;

namespace ReelNest.Api.Acquisition
{
    /// <summary>
    /// What one <c>yt-dlp</c> progress line says about the current file of a download job (R96):
    /// percent, and size, speed and ETA as <c>yt-dlp</c> prints them.
    /// </summary>
    public sealed record DownloadProgress(double Percent, string? Size, string? Speed, string? Eta)
    {
        // "[download]  16.3% of  190.70KiB at    1.86MiB/s ETA 00:00" (with --newline).
        private static readonly Regex ProgressLine = new(
            @"^\[download\]\s+(?<percent>\d+(?:\.\d+)?)% of\s+(?<size>\S+)\s+at\s+(?<speed>\S+)\s+ETA\s+(?<eta>\S+)\s*$",
            RegexOptions.CultureInvariant);

        // The closing line of a file: "[download] 100% of  190.70KiB in 00:00:00 at 252.45KiB/s".
        private static readonly Regex ClosingLine = new(
            @"^\[download\]\s+(?<percent>\d+(?:\.\d+)?)% of\s+(?<size>\S+)\s+in\s+\S+\s+at\s+(?<speed>\S+)\s*$",
            RegexOptions.CultureInvariant);

        private const string DestinationLine = "[download] Destination: ";

        /// <summary>The progress a stdout line gives, or null when it is no progress line.</summary>
        public static DownloadProgress? Parse(string line)
        {
            var match = ProgressLine.Match(line);
            if (!match.Success)
            {
                match = ClosingLine.Match(line);
                if (!match.Success)
                {
                    return null;
                }
            }

            var eta = match.Groups["eta"];
            return new DownloadProgress(
                double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture),
                match.Groups["size"].Value,
                match.Groups["speed"].Value,
                eta.Success ? eta.Value : null);
        }

        /// <summary>Whether a stdout line starts the next file of the download.</summary>
        public static bool IsDestination(string line) => line.StartsWith(DestinationLine, StringComparison.Ordinal);
    }
}
