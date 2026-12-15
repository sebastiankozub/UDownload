namespace ReelNest.Api.Host
{
    /// <summary>The config folder: holds <c>appsettings.json</c> for API settings without an <c>.env</c> line.</summary>
    public static class ConfigFolder
    {
        public const string FileName = "appsettings.json";

        /// <summary>
        /// Every setting commented out: a value written here would win over the shipped <c>appsettings.json</c> (R24)
        /// and freeze today's defaults in every install. Uncomment a line to change it.
        /// </summary>
        internal const string Template = """
            // API settings for this install. Values set in .env win over this file;
            // this file wins over the defaults shipped in the image.
            // Uncomment a line (and the section around it) to change a setting, then restart the API.
            {
              // "Cors": {
              //   "AllowedOrigins": [ "http://localhost:64100", "http://localhost:64200" ],
              //   "FrontOrigin": "http://localhost:64200"
              // },
              // "Storage": {
              //   "DownloadsPath": "/home/app/downloads",
              //   "DataPath": "/home/app/data"
              // },
              // "YtDlp": {
              //   "CookiesFilePath": "/home/app/cookies/youtube.txt",
              //   "UseCookies": true,
              //   "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Safari/537.36",
              //   "RateLimit": "2M",
              //   "SleepRequestsSeconds": 1,
              //   "MaxSleepIntervalSeconds": 3,
              //   "ExtractorArgs": "",
              //   "Retries": 6,
              //   "FragmentRetries": 6,
              //   "SearchTimeoutSeconds": 600,
              //   "DownloadTimeoutSeconds": 7200
              // }
            }

            """;

        /// <summary>Writes the default <c>appsettings.json</c> into <paramref name="folder"/> when it is missing (R23).</summary>
        public static void EnsureDefaults(string folder)
        {
            var file = Path.Combine(folder, FileName);
            if (File.Exists(file))
                return;

            File.WriteAllText(file, Template);
        }
    }
}
