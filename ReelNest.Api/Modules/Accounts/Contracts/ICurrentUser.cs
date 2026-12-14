namespace ReelNest.Api.Accounts.Contracts
{
    /// <summary>
    /// The current user: who a request is, read the same way in every auth mode (decision 003).
    /// Other modules filter their data by <see cref="UserId"/>.
    /// </summary>
    public interface ICurrentUser
    {
        /// <summary>Our user id (the <c>app_user_id</c> claim), never a login key.</summary>
        Guid UserId { get; }

        bool IsAdmin { get; }
    }
}
