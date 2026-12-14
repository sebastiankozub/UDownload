namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// A user in our data (decision 005): id, name and role. Survives a change of auth mode; the sign-in side
    /// reaches it through a <see cref="Login"/>. In <c>none</c> mode there are no rows, only the Owner in code.
    /// </summary>
    public sealed class AppUser
    {
        private AppUser() { }

        public Guid Id { get; private set; }

        public string Name { get; private set; } = "";

        /// <summary><see cref="AccountClaims.AdminRole"/> or <see cref="AccountClaims.UserRole"/>.</summary>
        public string Role { get; private set; } = "";

        /// <summary>False for a disabled user: cannot sign in, and their sessions end (R58).</summary>
        public bool Enabled { get; private set; } = true;

        /// <summary>
        /// True for a waiting sign-up (R69): created by a sign-up under <c>approval</c> and never enabled since.
        /// Enabling ends it for good; disabling never starts it.
        /// </summary>
        public bool Waiting { get; private set; }

        public bool IsOwner => Id == OwnerUser.Id;

        internal static AppUser Owner() =>
            new() { Id = OwnerUser.Id, Name = OwnerUser.Name, Role = AccountClaims.AdminRole };

        internal static AppUser New(string name, string role) =>
            new() { Id = Guid.NewGuid(), Name = name, Role = role };

        /// <summary>A sign-up under <c>approval</c>: not enabled, waiting for an admin (R69).</summary>
        internal static AppUser WaitingSignUp(string name, string role) =>
            new() { Id = Guid.NewGuid(), Name = name, Role = role, Enabled = false, Waiting = true };

        internal void SetEnabled(bool enabled)
        {
            Enabled = enabled;
            if (enabled)
                Waiting = false;
        }

        internal void SetRole(string role) => Role = role;
    }

    /// <summary>A login: <c>(provider, key)</c> pointing to a user; at most one per provider and user (decision 005).</summary>
    public sealed class Login
    {
        /// <summary>The provider of a login from an Identity account in <c>local</c> mode; the key is the account id.</summary>
        public const string Local = "local";

        private Login() { }

        public string Provider { get; private set; } = "";

        public string Key { get; private set; } = "";

        public Guid UserId { get; private set; }

        internal static Login For(string provider, string key, Guid userId) =>
            new() { Provider = provider, Key = key, UserId = userId };
    }
}
