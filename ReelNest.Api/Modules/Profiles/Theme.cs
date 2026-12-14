using System.Text.RegularExpressions;

namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// A colour look of the whole app: a name and two seed colours, primary and tertiary; the browser generates
    /// its dark and light variants from them (R76, decision 002). Built-in themes ship with the app, own themes an admin adds.
    /// </summary>
    public sealed class Theme
    {
        private Theme() { }

        /// <summary>A built-in theme's lower-case name, or an own theme's generated id.</summary>
        public string Id { get; private set; } = "";

        public string Name { get; private set; } = "";

        /// <summary>The name's <see cref="ThemeName.Key"/>, unique among all themes (R76).</summary>
        public string NameKey { get; private set; } = "";

        /// <summary><c>#rrggbb</c>, lower case.</summary>
        public string Primary { get; private set; } = "";

        /// <summary><c>#rrggbb</c>, lower case.</summary>
        public string Tertiary { get; private set; } = "";

        public bool BuiltIn { get; private set; }

        public bool Enabled { get; private set; }

        /// <summary>The admin's stored default (R78); at most one theme has it.</summary>
        public bool IsDefault { get; private set; }

        /// <summary>UTC; the order after the built-ins, oldest first.</summary>
        public DateTime CreatedAt { get; private set; }

        internal static Theme Create(string id, ThemeName name, SeedColour primary, SeedColour tertiary, bool builtIn, DateTime createdAt) => new()
        {
            Id = id,
            Name = name.Value,
            NameKey = name.Key,
            Primary = primary.Value,
            Tertiary = tertiary.Value,
            BuiltIn = builtIn,
            Enabled = true,
            CreatedAt = createdAt,
        };

        internal void SetEnabled(bool enabled) => Enabled = enabled;

        internal void SetDefault(bool isDefault) => IsDefault = isDefault;
    }

    /// <summary>A theme's name: the same length and trimming as a profile's name (R44, R76).</summary>
    public sealed record ThemeName
    {
        private ThemeName(string value) => Value = value;

        public string Value { get; }

        public string Key => Value.ToLowerInvariant();

        public static ThemeName Parse(string? text) =>
            ProfileName.TryClean(text, out var value)
                ? new ThemeName(value)
                : throw new ThemeRefused(ThemeRefusal.Invalid, $"A theme name has 1 to {ProfileName.MaxLength} characters");
    }

    /// <summary>A seed colour as <c>#rrggbb</c>, kept in lower case (R76).</summary>
    public sealed partial record SeedColour
    {
        private SeedColour(string value) => Value = value;

        public string Value { get; }

        public static SeedColour Parse(string? text, string what) =>
            text is not null && HexColour().IsMatch(text.Trim())
                ? new SeedColour(text.Trim().ToLowerInvariant())
                : throw new ThemeRefused(ThemeRefusal.Invalid, $"The {what} colour is written as #rrggbb");

        [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
        private static partial Regex HexColour();
    }

    /// <summary>Why a change to the themes was refused.</summary>
    public enum ThemeRefusal
    {
        Invalid,
        Conflict,
        NotFound,
    }

    /// <summary>A change the theme rules do not allow; the message is for the admin.</summary>
    public sealed class ThemeRefused(ThemeRefusal reason, string message) : Exception(message)
    {
        public ThemeRefusal Reason { get; } = reason;
    }
}
