using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UtubeRest.Accounts
{
    /// <summary>
    /// The family's users, for admins in <c>local</c> mode (R56): 404 in other modes, 403 for a member.
    /// The owner cannot be disabled, lose admin or get a password from here (R61).
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = AccountClaims.AdminRole)]
    public class UsersController(AuthSettings settings, IServiceProvider services) : ControllerBase
    {
        /// <summary>Every user, sorted by name, the owner marked.</summary>
        [HttpGet]
        public Task<IActionResult> Get(CancellationToken cancellationToken) =>
            Run(async admin => Ok(await admin.ListAsync(cancellationToken)));

        /// <summary>201 with the new user; 400 naming a field R57 refuses, 409 for a taken e-mail.</summary>
        [HttpPost]
        [Consumes("application/json")]
        public Task<IActionResult> Post(CreateUserRequest request, CancellationToken cancellationToken) =>
            Run(async admin => StatusCode(StatusCodes.Status201Created,
                await admin.CreateAsync(request.Name, request.Email, request.Password, request.Role, cancellationToken)));

        /// <summary>Disables or enables a user (R58): 204; 404 for no such user, 409 for the owner (R61).</summary>
        [HttpPut("{id:guid}/enabled")]
        [Consumes("application/json")]
        public Task<IActionResult> PutEnabled(Guid id, EnabledRequest request, CancellationToken cancellationToken) =>
            Run(async admin => Changed(await admin.SetEnabledAsync(id, request.Enabled, cancellationToken)));

        /// <summary>Makes a user admin or member (R60): 204; 400 for another role, 404 for no such user, 409 for the owner (R61).</summary>
        [HttpPut("{id:guid}/role")]
        [Consumes("application/json")]
        public Task<IActionResult> PutRole(Guid id, RoleRequest request, CancellationToken cancellationToken) =>
            Run(async admin => Changed(await admin.SetRoleAsync(id, request.Role, cancellationToken)));

        /// <summary>Resets a user's password (R59): 204; 400 for a short one, 404 for no such user, 409 for the owner (R61).</summary>
        [HttpPut("{id:guid}/password")]
        [Consumes("application/json")]
        public Task<IActionResult> PutPassword(Guid id, PasswordRequest request, CancellationToken cancellationToken) =>
            Run(async admin => Changed(await admin.SetPasswordAsync(id, request.Password, cancellationToken)));

        private IActionResult Changed(bool found) => found ? NoContent() : NotFound();

        /// <summary>The admin side of <c>local</c> mode, or 404; a refused change as a problem (400 or 409).</summary>
        private async Task<IActionResult> Run(Func<UserAdmin, Task<IActionResult>> action)
        {
            if (settings.Mode != AuthMode.Local)
                return NotFound();
            try
            {
                return await action(services.GetRequiredService<UserAdmin>());
            }
            catch (UserRefused refused)
            {
                return Problem(
                    detail: refused.Message,
                    statusCode: refused.Reason == UserRefusal.InvalidField ? StatusCodes.Status400BadRequest : StatusCodes.Status409Conflict);
            }
        }
    }

    public sealed record CreateUserRequest(string? Name, string? Email, string? Password, string? Role);

    public sealed record EnabledRequest(bool? Enabled);

    public sealed record RoleRequest(string? Role);

    public sealed record PasswordRequest(string? Password);
}
