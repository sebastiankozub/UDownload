# UI-7: user-theme

Status: done
Roadmap: | UI-7 | user-theme | set a theme per profile on `/profiles` among the enabled ones (decision 005), applied when switching profiles and before the first render; the dark/light switch stays per browser | done |

## Goal

The user can give each of their profiles its own colour theme, from the top bar or on `/profiles`, and sees it in every browser where that profile is current, without a flash of another theme.

## Out of scope

- The dark/light switch per profile: it stays per browser (decision 002).
- Telling the user that their profile's theme was disabled or deleted (idea in `docs/dev/ideas.md`): the default shows silently.
- Editing own themes (idea from UI-5).
- A theme for the sign-in page other than the one this browser showed last (UI-5 behaviour stays).

## Domain

- **Profile theme** (new, replaces **Theme pick**): the theme a profile chose, stored on the profile (`theme_id` on `profiles_profile`, none = follow the default theme); applies while it names an enabled theme, otherwise the default theme. Disabling a theme keeps the choice, so enabling it again brings it back.
- R80 refined: the current profile's theme applies while it names an enabled theme, otherwise the default theme; the dark/light switch stays separate and per browser.
- R81 (new): a profile's theme is set only on one of the user's own profiles (404 otherwise, R46) and only to an enabled theme (unknown 400, disabled 409); none clears it; nothing changes on a refusal.
- R82 (new): a theme a browser picked before UI-7 (`colourTheme` in `localStorage`) is saved once onto the current profile when that profile has no theme and the pick names an enabled theme; either way the browser forgets the pick.
- Unchanged: R46, R47, R49 (the list is read again after every change), R77, R78.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | a new user | `GET api/Profiles` | the first profile has `themeId: null` | `ProfileThemeTests.AProfile_StartsWithoutATheme` | [x] |
| 2 | profiles Home and Kids | `PUT api/Profiles/{Kids}/theme {themeId:"rose"}` | 200 with Kids' view, `themeId: "rose"`; read again: Kids rose, Home still null | `ProfileThemeTests.SettingATheme_KeepsItOnThatProfile` | [x] |
| 3 | Kids has rose | `PUT .../theme {themeId:null}` | 200, `themeId: null` | `ProfileThemeTests.ClearingTheTheme_FollowsTheDefault` | [x] |
| 4 | Kids has rose; Violet disabled | set `nope` / `violet` / on an unknown or another user's profile | 400 / 409 / 404 / 404; Kids still rose | `ProfileThemeTests.SettingATheme_FollowsTheRules` | [x] |
| 5 | Green and Rose enabled, default Green | the current profile has rose; then none; then a disabled or deleted theme's id | Rose is applied and its seeds saved for the next start; then Green; then Green, and the top bar ticks Green | `app.component.spec` "profile theme (UI-7)" | [x] |
| 6 | current profile Home with none | the user picks Rose in the top-bar menu | `PUT Profiles/{Home}/theme {themeId:"rose"}`, the profiles are read again, Rose shows; refused: read again, the API's theme shows | `app.component.spec` "profile theme (UI-7)" | [x] |
| 7 | Home has rose, Kids has green | the user switches to Kids in the profile dropdown | after the profiles are read again Green shows, without a page reload | `app.component.spec` "profile theme (UI-7)" | [x] |
| 8 | the browser saved `colourTheme: "rose"` (UI-5) | the app starts: current profile has none / has green / the pick is disabled | Rose saved onto the profile and shown / Green shown / default shown; the key is removed in all three | `colour-themes.spec.ts` | [x] |
| 9 | `/profiles` with Home (rose) and Kids (none) | the page shows | each row has a theme choice: "Default" and the enabled themes, Home on Rose, Kids on Default; a disabled theme a profile still names shows as Default | `profiles.component.spec.ts` | [x] |
| 10 | `/profiles` | the user sets Kids to Green / Home to Default | `PUT` with `green` / `null` for that profile, then the list is read again; the shown theme changes only when the row is the current profile | `profiles.component.spec.ts` | [x] |
| 11 | Home has rose, last shown in this browser | reload the page; then sign in on a second browser as the same user with Home current | no flash of Azure on reload; the second browser shows Rose once the profiles are read | manual | [x] |

## Approach

Backend (`UtubeRest/Modules/Profiles/`):
1. `Profile.cs`: `ThemeId` (string?), internal `SetTheme`.
2. `ProfilesDbContext.cs`: column `theme_id`, nullable, no foreign key (a deleted own theme's Guid never comes back); migration `ProfileTheme`.
3. `UserProfiles.cs`: `SetTheme(Guid id, string? themeId, ThemeCatalogue themes)`: R81, refusals as `ProfileRefused` with new reasons.
4. `ProfileStore.cs`: `SetThemeAsync`, reading the themes in the same `BEGIN IMMEDIATE` transaction.
5. `ProfilesController.cs`: `PUT {id}/theme` with `ProfileThemeRequest(string? ThemeId)`; `ProfileView` gains `ThemeId`.
6. Tests `UtubeRest.Tests/Profiles/ProfileThemeTests.cs`; regenerate `openapi.json` and `routes.txt` fixtures.

Frontend (`UtubeFront/src/app/`):
7. `service/utube.service.ts`: `Profile.themeId`, `setProfileTheme(id, themeId)`.
8. `themes/colour-themes.ts`: the shown theme from `ProfileList.current().themeId` (R80) instead of `localStorage`; `pick` sets the current profile's theme, then the profiles are read again; adopt the UI-5 pick once (R82). New `colour-themes.spec.ts`.
9. `theme.ts`: `colourThemeKey` kept only for R82; `shownColoursKey` and `main.ts` unchanged.
10. `app.component.*`: menu ticks the current profile's theme; switching profile needs nothing more than the re-read (R49).
11. `profiles/profiles.component.{ts,html,css,spec.ts}`: theme choice per row.

Docs: `docs/dev/reference.md` (endpoint, `/profiles`), `docs/user/using.md`, `.dev-flow/domain.md` (Profile theme, R80-R82), `decisions/002-ui-look.md` (flash risk).

## Manual check

- [x] Give Home Rose and Kids Green; switch between them in the dropdown: the colours change at once, the dark/light switch stays as it was.
- [x] Reload on Home (Rose), dark and light: no Azure flash before Rose.
- [x] Open a private window, sign in as the same user (or in `none` mode), switch to Home: Rose shows.
- [x] A browser with a UI-5 pick (`localStorage.colourTheme`) and a profile without a theme: after a reload the profile has that theme on `/profiles` and the key is gone.
- [x] At 375 px the theme choice on `/profiles` fits.

## Notes

- 2026-12-14 decisions: a UI-5 browser pick is adopted once onto the current profile (R82); the theme can be set from the top-bar menu (current profile) and on `/profiles` (any own profile, with "Default").
- Before the first render the colours come from `colourThemeColours` (UI-5, `main.ts`): it holds the seeds shown last in this browser, so a reload shows the profile's theme. A different browser or a profile switch shows the last-shown theme until the profiles are read; accepted.
- Own theme ids are Guids, so a profile naming a deleted theme just follows the default; nothing is cleared on delete.
- 2026-12-14 manual checks, `none` mode on a throwaway data folder: (4) an old pick `orange` went onto Home and the key was removed; (1) switching Home (Rose) to Kids (Green) changed the colours without a reload, dark stayed; (2) recorded in an iframe from the first frame, dark and light: no style, then Rose before Angular rendered, never another colour; (3) `127.0.0.1` as a second browser with its storage cleared showed Rose from the profile; (5) at 375 px `scrollWidth` 375, the choice wraps beside the name.
- 2026-12-14 code review (high): fixed a refused theme change leaving the select on the unsaved choice and showing no reason (`ProfilesComponent.setTheme` puts it back and shows the `detail`), the choice shown as Default while the themes cannot be read (now hidden), and picking the ticked theme in the top bar pinning the default onto the profile (now sends nothing). Skipped: two quick changes may commit out of order (known gap 14, as switching profile).
