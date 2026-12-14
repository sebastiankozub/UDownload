namespace ReelNest.Api.Accounts
{
    /// <summary>
    /// The Owner: the admin with a fixed id, the same in every auth mode, so their profiles and data survive a mode change
    /// (decision 005). In <c>none</c> mode they exist only here: no user row, no login. Never change the id.
    /// </summary>
    public static class OwnerUser
    {
        public static readonly Guid Id = Guid.Parse("00000000-0000-0000-0000-000000000001");

        public const string Name = "Owner";
    }
}
