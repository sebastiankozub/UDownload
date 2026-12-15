namespace ReelNest.Api.Host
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

        /// <summary>The data folder as the API sees it; the host side is <c>DATA_DIR</c>.</summary>
        public string? DataPath { get; set; }

        public string DataRoot =>
            string.IsNullOrWhiteSpace(DataPath) ? DefaultDataPath : DataPath.Trim().TrimEnd('/');

        public const string DefaultDataPath = "/home/app/data";

        /// <summary>The app database: one SQLite file in the data folder, shared by every module.</summary>
        public string DatabaseFile => $"{DataRoot}/{DatabaseFileName}";

        public const string DatabaseFileName = "reelnest.db";

        /// <summary>The app database's file before the app was called ReelNest; moved to <see cref="DatabaseFile"/> on start (R87).</summary>
        public string OldDatabaseFile => $"{DataRoot}/{OldDatabaseFileName}";

        public const string OldDatabaseFileName = "udownload.db";

        /// <summary>
        /// Reuse SQLite connections (on unless set to false). The tests switch it off: when one thread returns a connection while
        /// another calls <c>SqliteConnection.ClearAllPools</c>, Microsoft.Data.Sqlite 8 can keep that connection open in a pool
        /// nothing clears any more, and Windows then cannot delete the file.
        /// </summary>
        public bool PoolConnections { get; set; } = true;
    }
}
