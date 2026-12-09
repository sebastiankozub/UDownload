using Microsoft.AspNetCore.Mvc;

namespace UtubeRest.Accounts
{
    /// <summary>Who is signed in; answers in every auth mode, in <c>none</c> with the Owner.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController(ICurrentUser currentUser, AuthSettings settings) : ControllerBase
    {
        /// <summary>The current user, and the mode, so the frontend knows whether to offer sign-in and sign-out.</summary>
        [HttpGet("me")]
        public Me Get() => new(
            currentUser.UserId,
            User.Identity?.Name ?? "",
            currentUser.IsAdmin,
            settings.Mode.ToString().ToLowerInvariant());
    }

    public sealed record Me(Guid Id, string Name, bool Admin, string Mode);
}
