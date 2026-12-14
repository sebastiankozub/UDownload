namespace ReelNest.Api.Accounts
{
    /// <summary>How people get in, picked with <c>AUTH_MODE</c> in <c>.env</c> (<c>Auth:Mode</c>; decision 003).</summary>
    public enum AuthMode
    {
        None,
        Local,
        Oidc,
    }

    /// <summary>Reads the auth mode setting (R40).</summary>
    public static class AuthModeSetting
    {
        public const string Key = "Auth:Mode";

        /// <summary>The <c>.env</c> name, read as it is when <see cref="Key"/> is unset (plain <c>docker run</c>, R51).</summary>
        public const string Variable = "AUTH_MODE";

        /// <summary>The mode from <see cref="Key"/>, or from <see cref="Variable"/> when that is missing or blank (R51).</summary>
        public static AuthMode Read(IConfiguration configuration) => Read(Setting(configuration, Key, Variable));

        /// <summary>
        /// The mode the API runs in: missing or blank is <c>none</c>, case and surrounding spaces do not matter.
        /// Throws for an unknown mode and for a mode not available yet, so the API does not start.
        /// </summary>
        public static AuthMode Read(string? value) => (value?.Trim().ToLowerInvariant() ?? "") switch
        {
            "" or "none" => AuthMode.None,
            "local" => AuthMode.Local,
            "oidc" => throw new InvalidOperationException("Auth mode 'oidc' is not available yet (AUTH-3); use none or local"),
            _ => throw new InvalidOperationException($"Unknown auth mode '{value}'; use none, local or oidc"),
        };

        /// <summary>A setting from its configuration key, or from its <c>.env</c> name when the key is missing or blank.</summary>
        internal static string? Setting(IConfiguration configuration, string key, string variable) =>
            string.IsNullOrWhiteSpace(configuration[key]) ? configuration[variable] : configuration[key];
    }
}
