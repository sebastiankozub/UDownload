namespace UtubeRest.Accounts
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

        /// <summary>
        /// The mode the API runs in: missing or blank is <c>none</c>, case and surrounding spaces do not matter.
        /// Throws for an unknown mode and for a mode not available yet, so the API does not start.
        /// </summary>
        public static AuthMode Read(string? value) => (value?.Trim().ToLowerInvariant() ?? "") switch
        {
            "" or "none" => AuthMode.None,
            "local" => throw NotAvailableYet("local", "AUTH-2"),
            "oidc" => throw NotAvailableYet("oidc", "AUTH-3"),
            _ => throw new InvalidOperationException($"Unknown auth mode '{value}'; use none, local or oidc"),
        };

        private static InvalidOperationException NotAvailableYet(string mode, string slice) =>
            new($"Auth mode '{mode}' is not available yet ({slice}); use none");
    }
}
