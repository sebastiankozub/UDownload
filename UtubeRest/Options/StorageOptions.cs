namespace UtubeRest.Options
{
    /// <summary>Where the API keeps files inside the container (section <c>Storage</c>).</summary>
    public class StorageOptions
    {
        public const string Section = "Storage";

        public string? DownloadsPath { get; set; }

        /// <summary>The downloads folder every download and listing uses (R25).</summary>
        public string DownloadsRoot =>
            string.IsNullOrWhiteSpace(DownloadsPath) ? DefaultDownloadsPath : DownloadsPath.Trim().TrimEnd('/');

        public const string DefaultDownloadsPath = "/home/app/downloads";
    }
}
