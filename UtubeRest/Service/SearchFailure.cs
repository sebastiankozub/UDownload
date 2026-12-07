namespace UtubeRest.Service
{
    /// <summary>Why a search ended before <c>yt-dlp</c> finished normally.</summary>
    public sealed record SearchFailure(string Kind, string Message)
    {
        public const string Failed = "failed";
        public const string Cookies = "cookies";
        public const string Outdated = "outdated";
        public const string Timeout = "timeout";
        public const string Rejected = "rejected";

        private const string ErrorPrefix = "ERROR: ";
        private const string ReportTail = "; please report this issue";

        /// <summary>yt-dlp messages that explain a search whatever its exit code (bot check may exit 0).</summary>
        private static readonly (string[] Phrases, SearchFailure Failure)[] Known =
        [
            (["not a bot"],
                new SearchFailure(Cookies, "YouTube asks to sign in: the cookies are missing or expired.")),
            (["n challenge solving failed", "Signature solving failed", "Only images are available"],
                new SearchFailure(Outdated, "yt-dlp is out of date: rebuild the image.")),
        ];

        /// <summary>The failure a finished command shows, or null when the search ended normally.</summary>
        public static SearchFailure? From(int exitCode, string stderr, bool timedOut)
        {
            if (timedOut)
            {
                return new SearchFailure(Timeout, "The search took longer than the time limit and was stopped; the results so far are kept.");
            }

            foreach (var (phrases, failure) in Known)
            {
                if (phrases.Any(p => stderr.Contains(p, StringComparison.OrdinalIgnoreCase)))
                {
                    return failure;
                }
            }

            if (exitCode == 0)
            {
                return null;
            }

            return new SearchFailure(Failed, ErrorMessage(stderr, exitCode));
        }

        private static string ErrorMessage(string stderr, int exitCode)
        {
            var line = stderr
                .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(l => l.StartsWith(ErrorPrefix, StringComparison.Ordinal));

            if (line is null)
            {
                return $"yt-dlp stopped with exit code {exitCode}.";
            }

            var message = line[ErrorPrefix.Length..];
            var tail = message.IndexOf(ReportTail, StringComparison.Ordinal);
            return tail >= 0 ? message[..tail] + "." : message;
        }
    }
}
