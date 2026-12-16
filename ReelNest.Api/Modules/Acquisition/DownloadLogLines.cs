using System.Globalization;
using System.Text.RegularExpressions;

namespace ReelNest.Api.Acquisition
{
    /// <summary>Which <c>yt-dlp</c> lines of one download job go to the log, and at which level (R94).</summary>
    /// <remarks>One per download. Stdout and stderr are pumped at the same time, so it takes a lock.</remarks>
    public sealed class DownloadLogLines
    {
        private const double Step = 10;

        // A progress line (with --newline): "[download]  16.3% of  190.70KiB at    1.86MiB/s ETA 00:00".
        private static readonly Regex ProgressLine = new(
            @"^\[download\]\s+(?<percent>\d+(?:\.\d+)?)% of .* ETA ", RegexOptions.CultureInvariant);

        private const string DestinationLine = "[download] Destination: ";

        private readonly object _gate = new();
        private double _nextPercent = Step;

        /// <summary>A stdout line: the level to log it at, or null to skip it.</summary>
        public LogLevel? Output(string line)
        {
            var match = ProgressLine.Match(line);
            if (!match.Success)
            {
                if (line.StartsWith(DestinationLine, StringComparison.Ordinal))
                {
                    // A new file: count its progress from 0 again.
                    lock (_gate)
                    {
                        _nextPercent = Step;
                    }
                }

                return LogLevel.Information;
            }

            var percent = double.Parse(match.Groups["percent"].Value, CultureInfo.InvariantCulture);
            lock (_gate)
            {
                if (percent < _nextPercent)
                {
                    return null;
                }

                _nextPercent = (Math.Floor(percent / Step) + 1) * Step;
                return LogLevel.Information;
            }
        }

        /// <summary>A stderr line: the level to log it at, or null to skip it.</summary>
        /// <remarks>Every stderr line is logged and none counts as progress.</remarks>
        public LogLevel? Error(string line) =>
            line.StartsWith("ERROR:", StringComparison.Ordinal) ? LogLevel.Error
            : line.StartsWith("WARNING:", StringComparison.Ordinal) ? LogLevel.Warning
            : LogLevel.Information;
    }
}
