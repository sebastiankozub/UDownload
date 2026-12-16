using Microsoft.EntityFrameworkCore;

namespace ReelNest.Api.Profiles
{
    /// <summary>Reads and saves one user's profiles in <c>profiles_profile</c>.</summary>
    public sealed class ProfileStore(ProfilesDbContext db)
    {
        /// <summary>The user's profiles; a user without any gets "Default" first (R45).</summary>
        public async Task<UserProfiles> ReadAsync(Guid userId, Guid? preferredId, CancellationToken cancellationToken)
        {
            var profiles = await LoadAsync(userId, preferredId, cancellationToken);
            if (profiles.All.Count > 0)
                return profiles;

            db.Profiles.Add(profiles.Add(ProfileName.Parse(UserProfiles.DefaultName), DateTime.UtcNow));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return profiles;
            }
            catch (DbUpdateException)
            {
                // Another first read stored "Default" between our read and write: the unique index kept ours out.
                db.ChangeTracker.Clear();
                var stored = await LoadAsync(userId, preferredId, cancellationToken);
                if (stored.All.Count == 0)
                    throw;
                return stored;
            }
        }

        /// <summary>Adds a profile after the user's others (R44).</summary>
        public Task<(UserProfiles Profiles, Profile Added)> AddAsync(Guid userId, Guid? preferredId, ProfileName name, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var added = profiles.Add(name, DateTime.UtcNow);
                db.Profiles.Add(added);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, added);
            }, cancellationToken);

        /// <summary>Null when the user has no such profile (R46).</summary>
        public Task<(UserProfiles Profiles, Profile? Renamed)> RenameAsync(Guid userId, Guid? preferredId, Guid id, ProfileName name, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var renamed = profiles.Rename(id, name);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, renamed);
            }, cancellationToken);

        /// <summary>Null when the user has no such profile (R46); the theme is checked against the themes in the same transaction (R81).</summary>
        public Task<(UserProfiles Profiles, Profile? Changed)> SetThemeAsync(Guid userId, Guid? preferredId, Guid id, string? themeId, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var themes = new ThemeCatalogue(await db.Themes.ToListAsync(cancellationToken), setting: null);
                var changed = profiles.SetTheme(id, themeId, themes);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, changed);
            }, cancellationToken);

        /// <summary>Null when the user has no such profile (R46).</summary>
        public Task<(UserProfiles Profiles, Profile? Changed)> SetDefaultsAsync(Guid userId, Guid? preferredId, Guid id, ProfileDefaults defaults, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var changed = profiles.SetDefaults(id, defaults);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, changed);
            }, cancellationToken);

        /// <summary>Null when the user has no such profile (R46).</summary>
        public Task<(UserProfiles Profiles, Profile? Changed)> SetSearchDefaultsAsync(Guid userId, Guid? preferredId, Guid id, SearchDefaults defaults, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var changed = profiles.SetSearchDefaults(id, defaults);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, changed);
            }, cancellationToken);

        /// <summary>Null when the user has no such profile (R46, R92).</summary>
        public Task<(UserProfiles Profiles, Profile? Changed)> SetLibraryGroupingAsync(Guid userId, Guid? preferredId, Guid id, LibraryGrouping grouping, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var profiles = await ReadAsync(userId, preferredId, cancellationToken);
                var changed = profiles.SetLibraryGrouping(id, grouping);
                await db.SaveChangesAsync(cancellationToken);
                return (profiles, changed);
            }, cancellationToken);

        /// <summary>False when the user has no such profile (R46); the last one is refused (R45).</summary>
        public Task<bool> RemoveAsync(Guid userId, Guid? preferredId, Guid id, CancellationToken cancellationToken) =>
            WriteAsync(async () =>
            {
                var removed = (await ReadAsync(userId, preferredId, cancellationToken)).Remove(id);
                if (removed is null)
                    return false;

                db.Profiles.Remove(removed);
                await db.SaveChangesAsync(cancellationToken);
                return true;
            }, cancellationToken);

        /// <summary>
        /// Reads and changes a user's profiles as one step, so the rules see what other requests saved (R44, R45):
        /// on SQLite the transaction starts with <c>BEGIN IMMEDIATE</c>, which takes the write lock before the read,
        /// and a second request waits for the first to commit.
        /// </summary>
        private async Task<T> WriteAsync<T>(Func<Task<T>> change, CancellationToken cancellationToken)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var result = await change();
            await transaction.CommitAsync(cancellationToken);
            return result;
        }

        private async Task<UserProfiles> LoadAsync(Guid userId, Guid? preferredId, CancellationToken cancellationToken) =>
            new(userId, preferredId: preferredId, profiles: await db.Profiles
                .Where(profile => profile.UserId == userId)
                .OrderBy(profile => profile.CreatedAt).ThenBy(profile => profile.Id)
                .ToListAsync(cancellationToken));
    }
}
