using Microsoft.EntityFrameworkCore;

namespace ReelNest.Api.Profiles
{
    /// <summary>The theme setting (<c>Themes:Default</c>, otherwise <c>DEFAULT_THEME</c>, R24, R51) and its warning (R78).</summary>
    public sealed class ThemeSetting(IConfiguration configuration, ILogger<ThemeSetting> logger)
    {
        private int _warned;

        public string? Value { get; } =
            string.IsNullOrWhiteSpace(configuration["Themes:Default"]) ? configuration["DEFAULT_THEME"] : configuration["Themes:Default"];

        /// <summary>Warns once per start when the setting names no enabled theme.</summary>
        public void WarnIfUnmatched(ThemeCatalogue catalogue)
        {
            if (catalogue.SettingUnmatched && Interlocked.Exchange(ref _warned, 1) == 0)
                logger.LogWarning("DEFAULT_THEME '{Setting}' names no enabled theme; using {Theme}", Value, catalogue.Default.Name);
        }
    }

    /// <summary>Reads and saves the install's themes in <c>profiles_theme</c>.</summary>
    public sealed class ThemeStore(ProfilesDbContext db, ThemeSetting setting)
    {
        public async Task<ThemeCatalogue> ReadAsync(CancellationToken cancellationToken)
        {
            var catalogue = new ThemeCatalogue(await db.Themes.ToListAsync(cancellationToken), setting.Value);
            setting.WarnIfUnmatched(catalogue);
            return catalogue;
        }

        /// <summary>
        /// Reads, changes and saves the themes as one step, so the rules see what other requests saved
        /// (as <see cref="ProfileStore"/>: <c>BEGIN IMMEDIATE</c> on SQLite).
        /// </summary>
        public async Task<T> WriteAsync<T>(Func<ThemeCatalogue, T> change, CancellationToken cancellationToken)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var catalogue = await ReadAsync(cancellationToken);
            var before = catalogue.All.ToList();
            var result = change(catalogue);
            db.Themes.AddRange(catalogue.All.Except(before));
            db.Themes.RemoveRange(before.Except(catalogue.All));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
    }
}
