using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UtubeRest.Accounts
{
    /// <summary>Who is signed in; answers in every auth mode, in <c>none</c> with the Owner. Signing in and out in <c>local</c>.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController(ICurrentUser currentUser, AuthSettings settings) : ControllerBase
    {
        /// <summary>The one answer to every failed sign-in, byte for byte (no trace id), so it tells nothing about the account.</summary>
        private static readonly ProblemDetails SignInRefused = new()
        {
            Title = "Wrong e-mail or password",
            Status = StatusCodes.Status401Unauthorized,
        };

        /// <summary>The current user, and the mode, so the frontend knows whether to offer sign-in and sign-out.</summary>
        [HttpGet("me")]
        public Me Get() => new(
            currentUser.UserId,
            User.Identity?.Name ?? "",
            currentUser.IsAdmin,
            settings.Mode.ToString().ToLowerInvariant());

        /// <summary>
        /// Signs in to <c>local</c> mode and sets the session cookie (R53). Every failure gets the same 401: unknown e-mail,
        /// wrong password, locked account. Not there in other modes.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("signin")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> SignIn(SignInRequest request, [FromServices] IServiceProvider services)
        {
            if (settings.Mode != AuthMode.Local)
                return NotFound();

            var user = await services.GetRequiredService<LocalSignIn>().Check(request.Email ?? "", request.Password ?? "");
            if (user is null)
                return Unauthorized(SignInRefused);

            await HttpContext.SignInAsync(LocalSignIn.Scheme, user, new AuthenticationProperties { IsPersistent = true });
            return NoContent();
        }

        /// <summary>Signs out of <c>local</c> mode: removes the session cookie (R55). Takes a JSON body, so another site cannot post it.</summary>
        [AllowAnonymous]
        [HttpPost("signout")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> SignOut(SignOutRequest _)
        {
            if (settings.Mode != AuthMode.Local)
                return NotFound();

            await HttpContext.SignOutAsync(LocalSignIn.Scheme);
            return NoContent();
        }
    }

    public sealed record Me(Guid Id, string Name, bool Admin, string Mode);

    public sealed record SignInRequest(string? Email, string? Password);

    public sealed record SignOutRequest;
}
