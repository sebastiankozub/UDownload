using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReelNest.Api.Accounts.Contracts;

namespace ReelNest.Api.Accounts
{
    /// <summary>Who is signed in; answers in every auth mode, in <c>none</c> with the Owner. Signing in, out and up in <c>local</c>.</summary>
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
        /// wrong password, locked account; only a disabled account with the right password gets 403 (R70), saying so, or saying it
        /// waits for an admin when it is a waiting sign-up (R69). Not there in other modes.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("signin")]
        [Consumes("application/json")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> SignIn(SignInRequest request, [FromServices] IServiceProvider services)
        {
            if (settings.Mode != AuthMode.Local)
                return NotFound();

            var check = await services.GetRequiredService<LocalSignIn>().Check(request.Email ?? "", request.Password ?? "");
            if (check.Waiting)
                return Problem(detail: "Your account is waiting for an admin's approval.", statusCode: StatusCodes.Status403Forbidden);
            if (check.Disabled)
                return Problem(detail: "This account is not enabled. Ask an admin.", statusCode: StatusCodes.Status403Forbidden);
            if (check.User is null)
                return Unauthorized(SignInRefused);

            await StartSession(check.User);
            return NoContent();
        }

        /// <summary>Who may sign up (R67, R71), so the sign-in page offers it or not; open without a session. Not there in other modes.</summary>
        [AllowAnonymous]
        [HttpGet("signup")]
        [ProducesResponseType<SignUpSetting>(StatusCodes.Status200OK)]
        public IActionResult GetSignUp() =>
            settings.Mode == AuthMode.Local ? Ok(new SignUpSetting(settings.SignUp.ToString().ToLowerInvariant())) : NotFound();

        /// <summary>
        /// Signs up to <c>local</c> mode as <c>LOCAL_SIGNUP</c> allows (R68): always a member; 403 when it is off, 400 / 409
        /// as an admin's create (R57). With <c>approval</c> the user is created disabled and gets no session; with
        /// <c>open</c> they are signed in at once.
        /// </summary>
        [AllowAnonymous]
        [HttpPost("signup")]
        [Consumes("application/json")]
        [ProducesResponseType<SignedUp>(StatusCodes.Status201Created)]
        public async Task<IActionResult> SignUp(SignUpRequest request, [FromServices] IServiceProvider services, CancellationToken cancellationToken)
        {
            if (settings.Mode != AuthMode.Local)
                return NotFound();
            if (settings.SignUp == SignUpMode.Off)
                return Problem(detail: "Sign-up is off", statusCode: StatusCodes.Status403Forbidden);

            System.Security.Claims.ClaimsPrincipal? session;
            try
            {
                session = await services.GetRequiredService<UserAdmin>().SignUpAsync(
                    request.Name, request.Email, request.Password, enabled: settings.SignUp == SignUpMode.Open, cancellationToken);
            }
            catch (UserRefused refused)
            {
                return Problem(detail: refused.Message, statusCode: refused.StatusCode);
            }

            if (session is not null)
                await StartSession(session);
            return StatusCode(StatusCodes.Status201Created, new SignedUp(Enabled: session is not null));
        }

        private Task StartSession(System.Security.Claims.ClaimsPrincipal user) =>
            HttpContext.SignInAsync(LocalSignIn.Scheme, user, new AuthenticationProperties { IsPersistent = true });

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

    /// <summary>The sign-up setting: <c>off</c>, <c>approval</c> or <c>open</c> (R67).</summary>
    public sealed record SignUpSetting(string SignUp);

    /// <summary>A sign-up's name, e-mail and password; any role sent along is ignored (R68).</summary>
    public sealed record SignUpRequest(string? Name, string? Email, string? Password);

    /// <summary>Whether the new user may use the app now (<c>open</c>) or waits for an admin (<c>approval</c>).</summary>
    public sealed record SignedUp(bool Enabled);
}
