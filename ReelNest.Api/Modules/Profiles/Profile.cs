namespace ReelNest.Api.Profiles
{
    /// <summary>One of a user's profiles (decision 005). Its user is known by id only (decision 006).</summary>
    public sealed class Profile
    {
        private Profile() { }

        public Guid Id { get; private set; }

        public Guid UserId { get; private set; }

        public string Name { get; private set; } = "";

        /// <summary>The name's <see cref="ProfileName.Key"/>, unique per user in the database (R44).</summary>
        public string NameKey { get; private set; } = "";

        /// <summary>UTC; the order of a user's profiles, oldest first (R47).</summary>
        public DateTime CreatedAt { get; private set; }

        /// <summary>The profile theme's id; null follows the default theme. Kept when that theme is disabled or deleted (R80).</summary>
        public string? ThemeId { get; private set; }

        /// <summary>The download kind of the profile defaults (R83): <c>audio</c>, <c>video</c>, <c>merge</c>, or null.</summary>
        public string? DownloadKind { get; private set; }

        /// <summary>The maximum height in pixels of the profile defaults (R83), or null for no limit.</summary>
        public int? MaxHeight { get; private set; }

        /// <summary>The preferred container of the profile defaults (R83): <c>mp4</c>, <c>webm</c>, or null.</summary>
        public string? Container { get; private set; }

        public ProfileDefaults Defaults => new(DownloadKind, MaxHeight, Container);

        /// <summary>The upload period of the search defaults (R85), or null for any time.</summary>
        public string? SearchUploaded { get; private set; }

        /// <summary>The length of the search defaults (R85), or null for any length.</summary>
        public string? SearchLength { get; private set; }

        /// <summary>The features of the search defaults (R85), comma separated, or null for none.</summary>
        public string? SearchFeatures { get; private set; }

        /// <summary>The source order of the search defaults (R85): <c>views</c>, or null for relevance.</summary>
        public string? SearchOrder { get; private set; }

        /// <summary>The video lists' sort key of the search defaults (R85), or null for relevance.</summary>
        public string? SortKey { get; private set; }

        /// <summary>The direction of <see cref="SortKey"/>: <c>asc</c> or <c>desc</c>; null with no sort key.</summary>
        public string? SortDirection { get; private set; }

        public SearchDefaults SearchDefaults => new(
            SearchUploaded,
            SearchLength,
            SearchFeatures?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [],
            SearchOrder,
            SortKey,
            SortDirection);

        /// <summary>Whether Downloaded files are grouped by video folder (library grouping, R92); off by default.</summary>
        public bool LibraryByVideo { get; private set; }

        public LibraryGrouping LibraryGrouping => new(LibraryByVideo);

        internal static Profile Create(Guid userId, ProfileName name, DateTime createdAt)
        {
            var profile = new Profile { Id = Guid.NewGuid(), UserId = userId, CreatedAt = createdAt };
            profile.Rename(name);
            return profile;
        }

        internal void Rename(ProfileName name)
        {
            Name = name.Value;
            NameKey = name.Key;
        }

        internal void SetTheme(string? themeId) => ThemeId = themeId;

        internal void SetDefaults(ProfileDefaults defaults)
        {
            DownloadKind = defaults.DownloadKind;
            MaxHeight = defaults.MaxHeight;
            Container = defaults.Container;
        }

        internal void SetSearchDefaults(SearchDefaults defaults)
        {
            SearchUploaded = defaults.Uploaded;
            SearchLength = defaults.Length;
            SearchFeatures = defaults.Features.Count == 0 ? null : string.Join(',', defaults.Features);
            SearchOrder = defaults.Order;
            SortKey = defaults.Sort;
            SortDirection = defaults.SortDirection;
        }

        internal void SetLibraryGrouping(LibraryGrouping grouping) => LibraryByVideo = grouping.ByVideo;
    }

    /// <summary>A profile's library grouping (R92): <paramref name="ByVideo"/> groups Downloaded files by video folder (R93).</summary>
    public sealed record LibraryGrouping(bool ByVideo);
}
