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
    }
}
