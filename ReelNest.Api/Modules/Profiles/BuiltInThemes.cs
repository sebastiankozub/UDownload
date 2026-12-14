namespace ReelNest.Api.Profiles
{
    /// <summary>
    /// The themes the app ships (R76), in the order the theme menu lists them. The seeds are the hues Angular Material's
    /// own palettes start from: Azure is today's look (<c>mat.$azure-palette</c> with <c>mat.$blue-palette</c>).
    /// </summary>
    public static class BuiltInThemes
    {
        public const string AzureId = "azure";

        private static readonly (string Name, string Primary, string Tertiary)[] Seeds =
        [
            ("Azure", "#0080ff", "#0000ff"),
            ("Green", "#00ff00", "#00ffff"),
            ("Rose", "#ff0080", "#ff0000"),
            ("Violet", "#8000ff", "#ff00ff"),
            ("Orange", "#ff8000", "#ffff00"),
        ];

        /// <summary>The built-ins' creation time: fixed, so they come before every own theme.</summary>
        public static readonly DateTime CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>New instances, all enabled; the database holds them from the <c>Themes</c> migration on.</summary>
        public static List<Theme> Create() => Seeds.Select((seed, index) => Theme.Create(
            seed.Name.ToLowerInvariant(), ThemeName.Parse(seed.Name),
            SeedColour.Parse(seed.Primary, "primary"), SeedColour.Parse(seed.Tertiary, "tertiary"),
            builtIn: true, CreatedAt.AddSeconds(index))).ToList();
    }
}
