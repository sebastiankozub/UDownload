using Microsoft.AspNetCore.Mvc;
using UtubeRest.Accounts;

namespace UtubeRest.Profiles
{
    /// <summary>The current user's profiles; another user's profile does not exist here (R46).</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ProfilesController(ICurrentUser currentUser, ProfileStore store) : ControllerBase
    {
        /// <summary>The user's profiles, oldest first, the current one marked.</summary>
        [HttpGet]
        public async Task<IEnumerable<ProfileView>> Get(CancellationToken cancellationToken)
        {
            var profiles = await store.ReadAsync(currentUser.UserId, cancellationToken);
            return profiles.All.Select(profile => View(profiles, profile));
        }

        /// <summary>201 with the new profile; 400 for a name R44 refuses.</summary>
        [HttpPost]
        public async Task<ActionResult<ProfileView>> Post(ProfileRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var (profiles, added) = await store.AddAsync(currentUser.UserId, ProfileName.Parse(request.Name), cancellationToken);
                return StatusCode(StatusCodes.Status201Created, View(profiles, added));
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>The renamed profile; 400 for a name R44 refuses, 404 for a profile the user does not have.</summary>
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ProfileView>> Put(Guid id, ProfileRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var (profiles, renamed) = await store.RenameAsync(currentUser.UserId, id, ProfileName.Parse(request.Name), cancellationToken);
                return renamed is null ? NotFound() : View(profiles, renamed);
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>204; 409 for the last profile (R45), 404 for a profile the user does not have.</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                return await store.RemoveAsync(currentUser.UserId, id, cancellationToken) ? NoContent() : NotFound();
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        private static ProfileView View(UserProfiles profiles, Profile profile) =>
            new(profile.Id, profile.Name, profile == profiles.Current);

        private ObjectResult Refusal(ProfileRefused refused) => Problem(
            detail: refused.Message,
            statusCode: refused.Reason == ProfileRefusal.LastProfile ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest);
    }

    public sealed record ProfileView(Guid Id, string Name, bool Current);

    public sealed record ProfileRequest(string? Name);
}
