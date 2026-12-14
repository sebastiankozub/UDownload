namespace UtubeRest.Profiles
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
    }
}
