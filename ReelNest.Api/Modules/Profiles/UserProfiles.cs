namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// One user's profiles, oldest first, and the rules over them (R44, R45, R47).
    /// <paramref name="preferredId"/> is the profile the browser's cookie names: a hint, used only when it is one of these profiles.
    /// </summary>
    public sealed class UserProfiles(Guid userId, IEnumerable<Profile> profiles, Guid? preferredId = null)
    {
        public const string DefaultName = "Default";

        private readonly List<Profile> _profiles = [.. profiles];

        public Guid UserId { get; } = userId;

        public IReadOnlyList<Profile> All => _profiles;

        /// <summary>The preferred profile when the user has it, otherwise the oldest (R47).</summary>
        public Profile Current => _profiles.Find(profile => profile.Id == preferredId) ?? _profiles[0];

        /// <summary>Adds a profile after the others: created at <paramref name="now"/>, or just after the newest when the clock has not moved.</summary>
        public Profile Add(ProfileName name, DateTime now)
        {
            RefuseTaken(name, except: null);
            var newest = _profiles.Count == 0 ? DateTime.MinValue : _profiles[^1].CreatedAt;
            var profile = Profile.Create(UserId, name, now > newest ? now : newest.AddTicks(1));
            _profiles.Add(profile);
            return profile;
        }

        /// <summary>Null when the user has no such profile.</summary>
        public Profile? Rename(Guid id, ProfileName name)
        {
            var profile = Find(id);
            if (profile is null)
                return null;

            RefuseTaken(name, except: profile);
            profile.Rename(name);
            return profile;
        }

        /// <summary>Null when the user has no such profile; the last one is never removed (R45).</summary>
        public Profile? Remove(Guid id)
        {
            var profile = Find(id);
            if (profile is null)
                return null;

            if (_profiles.Count == 1)
                throw new ProfileRefused(ProfileRefusal.LastProfile, "The last profile cannot be deleted");
            _profiles.Remove(profile);
            return profile;
        }

        /// <summary>Null when the user has no such profile (R46); only an enabled theme, or none (R81).</summary>
        public Profile? SetTheme(Guid id, string? themeId, ThemeCatalogue themes)
        {
            var profile = Find(id);
            if (profile is null)
                return null;

            if (themeId is not null)
            {
                var theme = themes.All.FirstOrDefault(theme => theme.Id == themeId)
                    ?? throw new ProfileRefused(ProfileRefusal.UnknownTheme, "This theme does not exist");
                if (!theme.Enabled)
                    throw new ProfileRefused(ProfileRefusal.DisabledTheme, $"The theme {theme.Name} is disabled");
            }

            profile.SetTheme(themeId);
            return profile;
        }

        /// <summary>Null when the user has no such profile (R46).</summary>
        public Profile? SetDefaults(Guid id, ProfileDefaults defaults)
        {
            var profile = Find(id);
            profile?.SetDefaults(defaults);
            return profile;
        }

        /// <summary>Null when the user has no such profile (R46).</summary>
        public Profile? SetSearchDefaults(Guid id, SearchDefaults defaults)
        {
            var profile = Find(id);
            profile?.SetSearchDefaults(defaults);
            return profile;
        }

        /// <summary>Null when the user has no such profile (R46, R92).</summary>
        public Profile? SetLibraryGrouping(Guid id, LibraryGrouping grouping)
        {
            var profile = Find(id);
            profile?.SetLibraryGrouping(grouping);
            return profile;
        }

        private Profile? Find(Guid id) => _profiles.Find(profile => profile.Id == id);

        private void RefuseTaken(ProfileName name, Profile? except)
        {
            var taken = _profiles.Find(profile => profile != except && profile.NameKey == name.Key);
            if (taken is not null)
                throw new ProfileRefused(ProfileRefusal.DuplicateName, $"There is already a profile named {taken.Name}");
        }
    }
}
