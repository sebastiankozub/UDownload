# UI-5: themes (more-themes with theme-admin, UI-6 merged in)

Status: done
Roadmap: M2, UI-5 `themes` (UI-6 `theme-admin` merged into it on 2026-12-14)

## Goal

A user picks one of several colour themes (each with a dark and a light variant) from the top bar, and an admin enables and disables themes, sets the default for everyone and adds own themes from two colours.

## Out of scope

- A theme per profile (UI-7): until then the pick is kept per browser, like the dark/light switch.
- Editing an own theme: delete it and add it again.
- Fonts, layout or density per theme (decision 002: a theme only changes colours).
- More than two seed colours (secondary and neutral are derived).
- Telling users who picked a theme that an admin disabled it: they silently get the default.

## Domain

New words (added to `domain.md`): Theme, Built-in theme, Own theme, Default theme, Theme setting, Theme pick.

New rules R76-R80:

- R76: a theme is a name and two seed colours, primary and tertiary (`#rrggbb`); its dark and light variants are generated from them. Built-in: Azure (today's look), Green, Rose, Violet, Orange; they cannot be deleted. An own theme's name follows R44's length and trimming and is unique among all themes, ignoring case.
- R77: the default theme is always enabled: disabling it, deleting it and making a disabled theme default are refused (409). So at least one theme is always enabled.
- R78: the default theme is the admin's stored choice; without one, the theme the theme setting (`DEFAULT_THEME`) names (case ignored); otherwise Azure, with a warning in the log when the setting names no enabled theme.
- R79: every user reads the themes; only an admin changes them (403 otherwise), in every mode (in `none` the owner is admin).
- R80: a browser's theme pick applies while it names an enabled theme; otherwise the default applies. The dark/light switch stays separate and per browser.

Touched: R29 (`DEFAULT_THEME` explained in `.env.example`), R24 (setting order), R44 (name length).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a fresh install, no theme setting | a member reads `GET api/Themes` | the five built-ins, all enabled, Azure first and default, each with its two colours and `builtIn: true` | `ThemesEndpointTests.AFreshInstall_ListsTheBuiltInThemes_AzureDefault` | [x] |
| 2 | `DEFAULT_THEME` is `green` / `GREEN ` / `nope` / blank | the themes are read | the default is Green / Green / Azure with a warning / Azure | `DefaultThemeTests.TheSetting_PicksTheDefault` (Theory) | [x] |
| 3 | `DEFAULT_THEME=green` | an admin sets Rose as the default, then the themes are read | the default is Rose: the stored choice wins over the setting | `ThemesEndpointTests.TheAdminsDefault_WinsOverTheSetting` | [x] |
| 4 | the default is Azure | an admin disables Violet; then tries to disable Azure | Violet `enabled: false`; Azure 409 and stays enabled | `ThemesEndpointTests.DisablingTheDefault_IsRefused` | [x] |
| 5 | Violet is disabled | an admin makes Violet the default | 409; the default stays | `ThemesEndpointTests.ADisabledTheme_CannotBeTheDefault` | [x] |
| 6 | an admin | adds "Forest" `#2e7d32` / `#8d6e63`; then "  azure ", a blank name, a 41-character name, the colour `green` | Forest 201, enabled, `builtIn: false`; then 409 (name taken), 400, 400, 400 | `ThemesEndpointTests.AddingAnOwnTheme_FollowsTheRules` | [x] |
| 7 | Forest exists and is the default | an admin deletes Rose; Forest; an unknown id; then makes Azure the default and deletes Forest | 409 (built-in); 409 (default); 404; 204 and Forest is gone | `ThemesEndpointTests.DeletingATheme_FollowsTheRules` | [x] |
| 8 | `local` mode, a member | sets the default, disables, adds or deletes a theme | 403 each, nothing changes; the member's `GET` works | `ThemesEndpointTests.AMember_CannotChangeThemes` | [x] |
| 9 | the seeds of Azure (`mat.$azure-palette`, `mat.$blue-palette`) | the colours are generated | every `--mat-sys-*` colour role is a `light-dark(light, dark)` pair, and primary and tertiary match what `mat.theme` builds today | `theme-colours.spec.ts` | [x] |
| 10 | the API lists Azure, Green (picked in this browser), Violet disabled | the top bar opens the theme menu; then the user picks Rose | the menu shows the enabled themes with Green ticked, no Violet; Rose applies and is saved in the browser; the dark/light switch is unchanged | `app.component.spec.ts` | [x] |
| 11 | the browser picked Violet, which an admin disabled since; the default is Green | the app starts | Green applies and the saved pick is cleared | `theme.spec.ts`, `app.component.spec.ts` | [x] |
| 12 | an admin on `/themes` | the page shows the themes; the admin toggles Enabled, presses Make default, adds Forest with two colour pickers, deletes Forest after confirming | the default row is marked "Default" and offers no Disable or Delete; built-ins offer no Delete; after every answer the list is read again; a refusal shows the API's `detail` | `themes.component.spec.ts` | [x] |
| 13 | a member; an admin | open the menu | "Themes" only for the admin, in every mode | `app.component.spec.ts` | [x] |
| 14 | the browser picked Rose | reload the app; open `/sign-in` | no flash of Azure before Rose; the sign-in page (which asks the API nothing) shows Rose | manual | [x] |

## Approach

1. Backend, `UtubeRest/Modules/Profiles/`:
   - `Theme.cs` (name, two seed colours, built-in or own), `ThemeName` (reusing `ProfileName`'s trimming and length), `SeedColour` (`#rrggbb`), `BuiltInThemes`.
   - `ThemeCatalogue` (the rules R76-R78, plain), `ThemeStore` (read and save in one transaction, like `ProfileStore`).
   - `ProfilesDbContext`: tables `profiles_theme` (own themes, and the enabled flag of built-ins) and `profiles_theme_default` (the stored choice); migration `Themes`.
   - `ThemeSetting` (`Themes:Default`, otherwise `DEFAULT_THEME`, like `AuthSettings`); registered in `ProfilesSetup`.
   - `ThemesController` (`api/Themes`): `GET`, `POST`, `DELETE {id}`, `PUT {id}/enabled`, `PUT default`; admin-only writes with `[Authorize(Roles = AccountClaims.AdminRole)]` on the actions.
2. Tests: `UtubeRest.Tests/Profiles/ThemesEndpointTests.cs`, `DefaultThemeTests.cs`; route and OpenAPI snapshots in `Architecture/`.
3. `.env.example`: `# DEFAULT_THEME=azure` with its explanation (R29).
4. Frontend, `UtubeFront/`:
   - `npm install @material/material-color-utilities` (restart `ng serve`).
   - `theme-colours.ts`: seeds to the `--mat-sys-*` colour roles as `light-dark()`; `theme.ts`: the pick (`colourTheme` in localStorage, with the picked theme's seeds so it applies before the API answers), applying and clearing it.
   - `utube.service.ts`: the `Themes` calls.
   - `app.component.*`: the theme menu next to the dark/light switch; the menu entry "Themes" for admins.
   - `themes/themes.component.*` (`/themes`), its confirm-delete dialog, `app-routing.module.ts`, `app.module.ts`.
   - `styles.scss` keeps Azure as the start colours.
5. Docs: `docs/dev/reference.md` (endpoints, screens), `docs/user/using.md`, `docs/user/settings.md` (`DEFAULT_THEME`), `decisions/002-ui-look.md` (the runtime-palette risk).

## Manual check

- [x] Example 14: pick Rose, reload, and see no flash of Azure; open `/sign-in` in the same browser and see Rose.
  2026-12-14: done on a throwaway `DATA_DIR`. Rose stays after a reload; in `local` mode, after signing out, `/sign-in` shows Rose with no `Themes` call (the colours come from `colourThemeColours`, applied in `main.ts` before Angular renders).
- [x] Each built-in theme in dark and light: text, buttons, chips and the Users page's marks are readable.
  2026-12-14: Rose and Orange looked at in both; for all five, the text-on-background pairs (surface, primary, the primary, secondary, tertiary and error containers the marks use, surface-variant text) are at least 6.2:1 in light and 7.2:1 in dark.
- [x] As admin, add an own theme with two colour pickers, make it the default; in another browser (no pick), it shows.
  2026-12-14: Forest added from the pickers, made default; with the browser's pick cleared it shows, and no pick is saved.
- [x] At phone width (375 px): the theme menu and `/themes` fit, with no sideways scrolling.
  2026-12-14: `scrollWidth` 375, rows wrap, the menu fits.

## Notes

- 2026-12-14: UI-5 and UI-6 were merged into one slice at the user's request. With 14 examples the slice is above the usual ten; it could be split again along the old line (examples 1, 9-11, 14 / the rest).
- Decisions (user, 2026-12-14): themes live in the Profiles module (it already owns "profiles and their themes"); an own theme is two seed colours, primary and tertiary, generated at runtime with `@material/material-color-utilities` (the decision 002 spike); the admin's stored default wins over `DEFAULT_THEME` once set; the pick is per browser until UI-7.
- Example 9 (2026-12-14): the package rebuilds Azure with primary and tertiary from the seeds' own colours (`TonalPalette.fromInt`), secondary at the primary's hue with chroma 16, neutral 4, neutral variant 8, error hue 25 chroma 84. Primary and tertiary roles match `mat.theme` exactly; four in-between neutral tones (surface containers) differ by one step in one channel, because Material's prebuilt palettes came from an older version of the library. The spec allows that one step. So every theme, Azure included, is generated at runtime; `styles.scss` keeps Azure for the first visit.
- Built-in seeds are the hues Material's palettes start from: Azure `#0080ff`/`#0000ff` (today's look), Green `#00ff00`/`#00ffff`, Rose `#ff0080`/`#ff0000`, Violet `#8000ff`/`#ff00ff`, Orange `#ff8000`/`#ffff00`; they are rows from the `Themes` migration (`HasData`), so a later change of a seed needs a migration.
- The default is stored as `is_default` on one theme row, not in a table of its own. A theme setting naming no enabled theme logs one warning per start. With Azure disabled and nothing else chosen, the first enabled theme is the default (`DefaultThemeTests`).
- The delete confirmation reuses `ConfirmUserChangeDialogComponent` (title, name, hint, action) instead of a new dialog.
- Example 13 changed two older `app.component.spec.ts` expectations: the Owner in `none` mode is an admin, so the top bar now has a ninth link, Themes.
- A pick is kept only in the browser; the API never hears of it. The seeds shown last are kept too (`colourThemeColours`) and applied in `main.ts`, for example 14.
- Manual run (2026-12-14): the 🎨 emoji in the theme button had no glyph in the test browser (an empty box). The button now shows a dot in the shown theme's primary colour, with the theme's name in its label and tooltip.
- The production build now warns that the initial bundle (1.01 MB) is 8.35 kB over the 1 MB warning budget; the colour package is the likely cause. Left as is.
- Review (2026-12-14, `/code-review` medium): fixed a 409 "name exists" for any database error (now only the unique constraint), 404 instead of 400 for `PUT Themes/default` without an id, and the unmatched-setting warning while a default is stored (`ADefaultWithoutAnId_Is400`, `AStoredDefault_SilencesTheUnmatchedSetting`). The bundle budget warning went to the known gaps.
