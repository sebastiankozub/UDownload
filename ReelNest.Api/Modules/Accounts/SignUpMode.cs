namespace ReelNest.Api.Accounts
{
    /// <summary>Who may sign up in <c>local</c> mode, from <c>LOCAL_SIGNUP</c> in <c>.env</c> (R67, decision 003).</summary>
    public enum SignUpMode
    {
        /// <summary>No sign-up: only admins create users.</summary>
        Off,

        /// <summary>The default: a sign-up is created disabled until an admin enables it.</summary>
        Approval,

        /// <summary>A sign-up is enabled and signed in at once; for a trusted network only.</summary>
        Open,
    }
}
