using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReelNest.Api.Accounts.Contracts;

namespace ReelNest.Api.Profiles
{
    /// <summary>The install's themes: every user reads them, only an admin changes them, in every mode (R76-R79).</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class ThemesController(ICurrentUser currentUser, ThemeStore store) : ControllerBase
    {
        /// <summary>All themes, built-ins first, the default marked; disabled ones too (the theme menu shows only enabled ones).</summary>
        [HttpGet]
        public async Task<IEnumerable<ThemeView>> Get(CancellationToken cancellationToken) =>
            Views(await store.ReadAsync(cancellationToken));

        /// <summary>201 with the new own theme; 400 for a name or colour R76 refuses, 409 for a taken name.</summary>
        [HttpPost]
        public Task<IActionResult> Post(ThemeRequest request, CancellationToken cancellationToken) =>
            Change(catalogue =>
            {
                var added = catalogue.Add(ThemeName.Parse(request.Name),
                    SeedColour.Parse(request.Primary, "primary"), SeedColour.Parse(request.Tertiary, "tertiary"), DateTime.UtcNow);
                return StatusCode(StatusCodes.Status201Created, View(catalogue, added));
            }, cancellationToken);

        /// <summary>204; 409 for a built-in or the default theme, 404 for an unknown one (R76, R77).</summary>
        [HttpDelete("{id}")]
        public Task<IActionResult> Delete(string id, CancellationToken cancellationToken) =>
            Change(catalogue => { catalogue.Remove(id); return NoContent(); }, cancellationToken);

        /// <summary>204; disabling the default theme is 409 (R77).</summary>
        [HttpPut("{id}/enabled")]
        public Task<IActionResult> SetEnabled(string id, ThemeEnabledRequest request, CancellationToken cancellationToken) =>
            Change(catalogue => { catalogue.SetEnabled(id, request.Enabled ?? throw new ThemeRefused(ThemeRefusal.Invalid, "Say whether the theme is enabled")); return NoContent(); }, cancellationToken);

        /// <summary>204; stores the admin's default, which wins over the theme setting (R78); a disabled theme is 409 (R77).</summary>
        [HttpPut("default")]
        public Task<IActionResult> SetDefault(ThemeDefaultRequest request, CancellationToken cancellationToken) =>
            Change(catalogue =>
            {
                catalogue.MakeDefault(string.IsNullOrWhiteSpace(request.Id)
                    ? throw new ThemeRefused(ThemeRefusal.Invalid, "A theme id is needed")
                    : request.Id);
                return NoContent();
            }, cancellationToken);

        private async Task<IActionResult> Change(Func<ThemeCatalogue, IActionResult> change, CancellationToken cancellationToken)
        {
            if (!currentUser.IsAdmin)
                return Problem(detail: "Only admins can change themes.", statusCode: StatusCodes.Status403Forbidden);
            try
            {
                return await store.WriteAsync(change, cancellationToken);
            }
            catch (ThemeRefused refused)
            {
                return Problem(detail: refused.Message, statusCode: refused.Reason switch
                {
                    ThemeRefusal.NotFound => StatusCodes.Status404NotFound,
                    ThemeRefusal.Conflict => StatusCodes.Status409Conflict,
                    _ => StatusCodes.Status400BadRequest,
                });
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteErrorCode: 19 })
            {
                // Two admins added the same name at once: the unique index kept the second out (R76).
                return Problem(detail: "A theme with this name exists", statusCode: StatusCodes.Status409Conflict);
            }
        }

        private static IEnumerable<ThemeView> Views(ThemeCatalogue catalogue) => catalogue.All.Select(theme => View(catalogue, theme));

        private static ThemeView View(ThemeCatalogue catalogue, Theme theme) =>
            new(theme.Id, theme.Name, theme.Primary, theme.Tertiary, theme.BuiltIn, theme.Enabled, theme == catalogue.Default);
    }

    public sealed record ThemeView(string Id, string Name, string Primary, string Tertiary, bool BuiltIn, bool Enabled, bool Default);

    public sealed record ThemeRequest(string? Name, string? Primary, string? Tertiary);

    public sealed record ThemeEnabledRequest(bool? Enabled);

    public sealed record ThemeDefaultRequest(string? Id);
}
