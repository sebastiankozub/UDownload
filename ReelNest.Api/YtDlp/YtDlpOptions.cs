namespace ReelNest.Api.YtDlp
{
    public class YtDlpOptions
    {
        public string CookiesFilePath { get; set; } = "/home/cookies/youtube.txt";
        public bool UseCookies { get; set; } = true;

        public string? UserAgent { get; set; } =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Safari/537.36";
        public string? RateLimit { get; set; } = "2M";
        public int SleepRequestsSeconds { get; set; } = 1;
        public int MaxSleepIntervalSeconds { get; set; } = 3;
        public string? ExtractorArgs { get; set; }
        public int Retries { get; set; } = 6;
        public int FragmentRetries { get; set; } = 6;

        /// <summary>A search running longer is killed and reported as a timeout; zero or less means 600.</summary>
        public int SearchTimeoutSeconds { get; set; } = 600;

        /// <summary>A download running longer is stopped and logged as timed out; zero or less means 7200 (2 hours).</summary>
        public int DownloadTimeoutSeconds { get; set; } = 7200;

        public TimeSpan SearchTimeLimit() => TimeSpan.FromSeconds(SearchTimeoutSeconds > 0 ? SearchTimeoutSeconds : 600);

        public TimeSpan DownloadTimeLimit() => TimeSpan.FromSeconds(DownloadTimeoutSeconds > 0 ? DownloadTimeoutSeconds : 7200);
    }
}
