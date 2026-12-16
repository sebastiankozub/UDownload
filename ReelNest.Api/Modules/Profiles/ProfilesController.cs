using Microsoft.AspNetCore.Mvc;
using ReelNest.Api.Accounts;
using ReelNest.Api.Accounts.Contracts;

namespace ReelNest.Api.Profiles
{
    /// <summary>The current user's profiles; another user's profile does not exist here (R46).</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ProfilesController(ICurrentUser currentUser, ProfileStore store) : ControllerBase
    {
        /// <summary>The profile the browser's cookie names; only a hint, checked against the user's profiles (R47).</summary>
        private Guid? Preferred => ProfileCookie.Read(Request);

        /// <summary>The user's profiles, oldest first, the current one marked.</summary>
        [HttpGet]
        public async Task<IEnumerable<ProfileView>> Get(CancellationToken cancellationToken)
        {
            var profiles = await store.ReadAsync(currentUser.UserId, Preferred, cancellationToken);
            return profiles.All.Select(profile => View(profiles, profile));
        }

        /// <summary>
        /// Makes one of the user's profiles the browser's current one: 204 and the profile cookie (R47, R50);
        /// 404 for a profile the user does not have (R46), 400 for a body without an id.
        /// </summary>
        [HttpPut("current")]
        public async Task<IActionResult> Switch(SwitchRequest request, CancellationToken cancellationToken)
        {
            if (request.Id is not { } id)
                return Problem(detail: "A profile id is needed", statusCode: StatusCodes.Status400BadRequest);

            var profiles = await store.ReadAsync(currentUser.UserId, Preferred, cancellationToken);
            if (!profiles.All.Any(profile => profile.Id == id))
                return NotFound();

            ProfileCookie.Write(Response, id);
            return NoContent();
        }

        /// <summary>201 with the new profile; 400 for a name R44 refuses.</summary>
        [HttpPost]
        public async Task<ActionResult<ProfileView>> Post(ProfileRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var (profiles, added) = await store.AddAsync(currentUser.UserId, Preferred, ProfileName.Parse(request.Name), cancellationToken);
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
                var (profiles, renamed) = await store.RenameAsync(currentUser.UserId, Preferred, id, ProfileName.Parse(request.Name), cancellationToken);
                return renamed is null ? NotFound() : View(profiles, renamed);
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>The profile with its new theme; null follows the default (R80). 400 for an unknown theme, 409 for a disabled one, 404 for a profile the user does not have (R81).</summary>
        [HttpPut("{id:guid}/theme")]
        public async Task<ActionResult<ProfileView>> SetTheme(Guid id, ProfileThemeRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var (profiles, changed) = await store.SetThemeAsync(currentUser.UserId, Preferred, id, request.ThemeId, cancellationToken);
                return changed is null ? NotFound() : View(profiles, changed);
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>The profile with its new defaults; all null clears them. 400 for a value R83 refuses, 404 for a profile the user does not have.</summary>
        [HttpPut("{id:guid}/defaults")]
        public async Task<ActionResult<ProfileView>> SetDefaults(Guid id, ProfileDefaultsRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var defaults = ProfileDefaults.Parse(request.DownloadKind, request.MaxHeight, request.Container);
                var (profiles, changed) = await store.SetDefaultsAsync(currentUser.UserId, Preferred, id, defaults, cancellationToken);
                return changed is null ? NotFound() : View(profiles, changed);
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>The profile with its new search defaults; all null clears them. 400 for a value R85 refuses, 404 for a profile the user does not have.</summary>
        [HttpPut("{id:guid}/search-defaults")]
        public async Task<ActionResult<ProfileView>> SetSearchDefaults(Guid id, SearchDefaultsRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var defaults = SearchDefaults.Parse(request.Uploaded, request.Length, request.Features, request.Order, request.Sort, request.SortDirection);
                var (profiles, changed) = await store.SetSearchDefaultsAsync(currentUser.UserId, Preferred, id, defaults, cancellationToken);
                return changed is null ? NotFound() : View(profiles, changed);
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        /// <summary>The profile with its new library grouping. 400 without <c>byVideo</c>, 404 for a profile the user does not have (R92).</summary>
        [HttpPut("{id:guid}/library-grouping")]
        public async Task<ActionResult<ProfileView>> SetLibraryGrouping(Guid id, LibraryGroupingRequest request, CancellationToken cancellationToken)
        {
            if (request.ByVideo is not { } byVideo)
                return Problem(detail: "byVideo is needed", statusCode: StatusCodes.Status400BadRequest);

            var (profiles, changed) = await store.SetLibraryGroupingAsync(currentUser.UserId, Preferred, id, new LibraryGrouping(byVideo), cancellationToken);
            return changed is null ? NotFound() : View(profiles, changed);
        }

        /// <summary>204; 409 for the last profile (R45), 404 for a profile the user does not have.</summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                return await store.RemoveAsync(currentUser.UserId, Preferred, id, cancellationToken) ? NoContent() : NotFound();
            }
            catch (ProfileRefused refused)
            {
                return Refusal(refused);
            }
        }

        private static ProfileView View(UserProfiles profiles, Profile profile) =>
            new(profile.Id, profile.Name, profile == profiles.Current, profile.ThemeId, profile.Defaults, profile.SearchDefaults, profile.LibraryGrouping);

        private ObjectResult Refusal(ProfileRefused refused) => Problem(
            detail: refused.Message,
            statusCode: refused.Reason is ProfileRefusal.LastProfile or ProfileRefusal.DisabledTheme
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status400BadRequest);
    }

    /// <summary><paramref name="ThemeId"/>: the profile theme, null follows the default (R80). <paramref name="Defaults"/>: the profile defaults (R83), <paramref name="SearchDefaults"/> their search part (R85). <paramref name="LibraryGrouping"/>: how Downloaded files are grouped (R92).</summary>
    public sealed record ProfileView(Guid Id, string Name, bool Current, string? ThemeId, ProfileDefaults Defaults, SearchDefaults SearchDefaults, LibraryGrouping LibraryGrouping);

    public sealed record ProfileRequest(string? Name);

    public sealed record SwitchRequest(Guid? Id);

    /// <summary>Null clears the profile theme (R81).</summary>
    public sealed record ProfileThemeRequest(string? ThemeId);

    /// <summary>The profile defaults to store (R83); a null field is unset.</summary>
    public sealed record ProfileDefaultsRequest(string? DownloadKind, int? MaxHeight, string? Container);

    /// <summary>The library grouping to store (R92); a missing <paramref name="ByVideo"/> is refused.</summary>
    public sealed record LibraryGroupingRequest(bool? ByVideo);

    /// <summary>The search defaults to store (R85); a null field is unset, no features is none.</summary>
    public sealed record SearchDefaultsRequest(string? Uploaded, string? Length, IReadOnlyList<string>? Features, string? Order, string? Sort, string? SortDirection);
}
