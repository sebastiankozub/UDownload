namespace ReelNest.Api.Profiles
{
    /// <summary>The install's themes and their rules (R76-R78), without the database.</summary>
    public sealed class ThemeCatalogue
    {
        private readonly List<Theme> _themes;
        private readonly string? _settingKey;

        /// <param name="setting">The theme setting (<c>DEFAULT_THEME</c>): a theme's name, case and spaces ignored.</param>
        public ThemeCatalogue(IEnumerable<Theme> themes, string? setting)
        {
            _themes = themes.OrderByDescending(theme => theme.BuiltIn).ThenBy(theme => theme.CreatedAt).ThenBy(theme => theme.Id).ToList();
            _settingKey = ProfileName.TryClean(setting, out var name) ? name.ToLowerInvariant() : null;
        }

        /// <summary>Built-ins first in their order, then own themes, oldest first.</summary>
        public IReadOnlyList<Theme> All => _themes;

        /// <summary>The admin's stored choice; else the setting's theme; else Azure, or the first enabled theme when Azure is off (R78).</summary>
        public Theme Default =>
            _themes.FirstOrDefault(theme => theme.IsDefault && theme.Enabled)
            ?? Named
            ?? _themes.FirstOrDefault(theme => theme.Id == BuiltInThemes.AzureId && theme.Enabled)
            ?? _themes.FirstOrDefault(theme => theme.Enabled)
            ?? _themes[0];

        /// <summary>The setting is in use (no stored choice) but names no enabled theme: worth a warning (R78).</summary>
        public bool SettingUnmatched => _settingKey is not null && Named is null && !_themes.Any(theme => theme.IsDefault && theme.Enabled);

        private Theme? Named => _settingKey is null ? null : _themes.FirstOrDefault(theme => theme.NameKey == _settingKey && theme.Enabled);

        public Theme Find(string id) =>
            _themes.FirstOrDefault(theme => theme.Id == id) ?? throw new ThemeRefused(ThemeRefusal.NotFound, "This theme does not exist");

        /// <summary>The default theme stays enabled (R77).</summary>
        public void SetEnabled(string id, bool enabled)
        {
            var theme = Find(id);
            if (!enabled && theme == Default)
                throw new ThemeRefused(ThemeRefusal.Conflict, "The default theme stays enabled; make another theme the default first");
            theme.SetEnabled(enabled);
        }

        /// <summary>Stores the admin's choice; a disabled theme cannot be the default (R77).</summary>
        public void MakeDefault(string id)
        {
            var theme = Find(id);
            if (!theme.Enabled)
                throw new ThemeRefused(ThemeRefusal.Conflict, "A disabled theme cannot be the default; enable it first");
            foreach (var other in _themes)
                other.SetDefault(other == theme);
        }

        /// <summary>An own theme, enabled, after the others; its name unique among all themes (R76).</summary>
        public Theme Add(ThemeName name, SeedColour primary, SeedColour tertiary, DateTime createdAt)
        {
            if (_themes.Any(theme => theme.NameKey == name.Key))
                throw new ThemeRefused(ThemeRefusal.Conflict, "A theme with this name exists");
            var added = Theme.Create(Guid.NewGuid().ToString(), name, primary, tertiary, builtIn: false, createdAt);
            _themes.Add(added);
            return added;
        }

        /// <summary>Only an own theme that is not the default (R76, R77).</summary>
        public Theme Remove(string id)
        {
            var theme = Find(id);
            if (theme.BuiltIn)
                throw new ThemeRefused(ThemeRefusal.Conflict, "A built-in theme can be disabled, not deleted");
            if (theme == Default)
                throw new ThemeRefused(ThemeRefusal.Conflict, "The default theme cannot be deleted; make another theme the default first");
            _themes.Remove(theme);
            return theme;
        }
    }
}
