# USER-7: profiles-page

Status: in progress
Roadmap: M4, USER-7 `profiles-page` (split from USER-3 `profiles` on 2026-12-09)

## Goal

The user can see their current profile in a dropdown in the top bar and, from its "Manage profiles" link, create, rename and delete their profiles on `/profiles`.

## Out of scope

- Picking another profile in the dropdown, the cookie and the per-request check: USER-5 `profile-switch`. Until then the dropdown shows only the current profile (the oldest, R47) and "Manage profiles".
- A theme or defaults per profile on `/profiles` (UI-7, USER-6); handing a profile to another user (USER-4).
- Sign out or any account action in the dropdown (AUTH-2).
- A Profiles page link in the top bar or the phone page menu: `/profiles` is reached through "Manage profiles" (or by typing the address).
- Ordering profiles by hand; checking R44 in the browser (the API's message is shown as it comes).
- Any API change: `api/Profiles` stays as USER-3 left it.

## Domain

From `domain.md`: **Profile**, **Current profile**, **Current user**, **Screen size**; R44 (name 1-40, unique ignoring case), R45 (always one; the last cannot be deleted), R47 (current = oldest; deleting it makes the next oldest current), R30 (deleting asks first).

New in `domain.md`:

- **Profile dropdown**: the button in the top bar, right of the user's name, showing the current profile's name (on a phone its initial); its menu shows the current profile ticked and "Manage profiles".
- R48: a profile is deleted only after the user confirms; the user's only profile offers no Delete (R45).
- R49: the profiles shown in the top bar and on `/profiles` are the API's: after every change, and after every refused one, the list is read again, so the current profile shown follows R47.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `GET /api/Profiles` answers `Default` (current), `Kids` | the app opens on a desktop | the top bar reads, left to right: `Owner`, the profile button `Default`, the disk space, the theme switch; its menu shows `Default` ticked and "Manage profiles"; choosing "Manage profiles" opens `/profiles` and closes the menu | `app.component.spec.ts` "shows the current profile right of the user", "Manage profiles opens /profiles" | [x] |
| 2 | a phone; current profiles `kids`, then `2nd room` | the app opens | the button shows `K`, then `2`; its title and aria-label carry the full name | `app.component.spec.ts` "on a phone shows the profile's initial" | [x] |
| 3 | `GET /api/Profiles` answers 500 | the app opens | a button `Profiles` (no current profile to name) whose menu offers only "Manage profiles", so the page stays reachable; the user name, page links, disk space and theme switch still work (changed after the review, 2026-12-09) | `app.component.spec.ts` "keeps a Profiles button with Manage profiles when the call fails" | [x] |
| 4 | profiles `Default` (current), `Kids`; then only `Default`; then a failing `GET` | `/profiles` opens | rows in API order, `Default` marked "Current"; the bottom bar says "2 profiles"; with only `Default` its Delete is disabled, titled "The last profile cannot be deleted" (R45, R48); a failing read shows why and a Retry button in the bottom bar | `profiles.component.spec.ts` "lists ...", "offers no Delete on the only profile", "shows why the list failed" | [x] |
| 5 | `/profiles` with `Default` | the name field is empty or only spaces; then `" Music "` and Enter | Add is disabled while blank; Enter sends `POST {name:"Music"}`, the list is read again (R49) with `Music` last, and the field is emptied | `profiles.component.spec.ts` "adds a profile" | [x] |
| 6 | `/profiles` with `Default`, `Kids` | adding `kids`, the API answers 400 "There is already a profile named Kids" | the message shows under the field, the text stays; Add is disabled while the request runs | `profiles.component.spec.ts` "shows why a name was refused" | [x] |
| 7 | `/profiles` with `Default` (current), `Kids` | Rename on `Default`, type `Main`, Enter; then Rename on `Kids`, Escape; then Rename on `Kids` to `main` answering 400 | `PUT` with `Main`, the list is read again and the top bar button reads `Main` too; Escape sends nothing and shows `Kids`; the 400 `detail` shows in that row and its field stays open | `profiles.component.spec.ts` "renames ...", "cancels a rename", "shows why a rename was refused" | [x] |
| 8 | `/profiles` with `Default` (current), `Kids` | Delete on `Default`: Cancel, a click outside, then Delete | the dialog names `Default`; Cancel and the click outside send nothing; Delete sends `DELETE`, the list is read again: `Kids` is marked "Current" and the top bar button reads `Kids` (R47, R48) | `profiles.component.spec.ts` "asks before deleting", "deletes and the current profile moves" | [x] |
| 9 | the profile was deleted in another tab, or the last-but-one went at the same time | Rename or Delete answers 404, or Delete answers 409 | 404 says "This profile no longer exists", 409 shows the API's `detail`; either way the list is read again (R49) | `profiles.component.spec.ts` "reads the list again after a refusal" | [x] |
| 10 | the dev backend and `ng serve`, desktop and phone width | everything above against the real API, then a reload | as in rows 1-9; the profiles and the top bar name are still there after the reload and after `docker compose restart utuberest` | by hand | [x] |

## Approach

1. `UtubeFront/src/app/service/utube.service.ts`: `Profile { id, name, current }`; `getProfiles`, `addProfile`, `renameProfile`, `deleteProfile` on `api/Profiles`.
2. `UtubeFront/src/app/profiles/profile-list.ts` (new): root service with the list as a signal, the current profile, a load error and `reload()`, shared by the top bar and the page (R49).
3. `UtubeFront/src/app/app.component.{ts,html,css}`: the profile dropdown right of `.current-user` (`mat-menu`, initial on a phone), hidden when the list fails (examples 1-3).
4. `UtubeFront/src/app/profiles/profiles.component.{ts,html,css}` (new): add field, rows with Current mark, inline rename, Delete; status and Retry in the bottom bar through `cdkPortal` (examples 4-9). `profiles/confirm-delete-profile-dialog.component.*` (new), like `ConfirmDeleteDialogComponent` (example 8).
5. `app.module.ts` (declarations), `app-routing.module.ts`: route `profiles`.
6. Specs: `app.component.spec.ts` (answer `GET /api/Profiles` in `openApp`), `profiles/profiles.component.spec.ts` (new), `app-routing.module.spec.ts` (`/profiles`).
7. Docs: `docs/reference.md` (Frontend: the dropdown and `/profiles`; Profiles: drop "the screens come with USER-7"), `README.md` (What works today), `domain.md` (Profile dropdown, R48, R49), `roadmap.md`.

## Manual check

- [x] One backend running (lessons): `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --build utuberest`, then `cd UtubeFront; npm start`, `http://localhost:64100`.
- [x] Top bar: `Owner`, then the profile button with the current profile's name, then disk space and theme switch; the menu shows it ticked and "Manage profiles", which opens `/profiles`.
- [x] `/profiles`: add `Kids`; add `kids` → the API's message under the field; rename `Kids` to `Children`; Escape on a rename keeps the name.
- [x] Delete the current profile after Cancel once: the next oldest is marked Current and the top bar follows; the last profile's Delete is disabled.
- [x] Phone width (browser pane, then a reload; lessons): the button shows the initial, the page fits without sideways scrolling.
- [x] Reload and `docker compose restart utuberest`: the same profiles and top bar name.

## Notes

- Branch: `feat/profiles-page` from `master` (2026-12-09).
- Examples 1-10 approved by the user (2026-12-09).
- Decisions (user, 2026-12-09): the user's name stays in the top bar, with the profile dropdown right next to it (order: user, profile, disk space, theme switch); add and rename inline on the page, Delete asks in a dialog; no page link for Profiles, only "Manage profiles".
- No `yt-dlp` or other external behaviour involved; the API is USER-3's, checked by hand there.
- The current user and the profiles stay two calls: `Account/me` says who, `api/Profiles` which profiles; a failure of one hides only its own part.
- Until USER-5 the menu lists only the current profile; USER-5 adds the others to the same menu.
- Implemented 2026-12-09, rows 1-9 test-first (`app.component.spec.ts`, `profiles/profiles.component.spec.ts`, and `/profiles` in `app-routing.module.spec.ts`).
- Add and rename send the trimmed name. The page does not check R44 itself: it shows the API's `detail` and keeps the typed text. A refused add or rename also reads the list again (R49).
- A rename answered 404 closes the field and shows "This profile no longer exists." above the list (the row is gone after the read), like a delete answered 404.
- The rename field gets the focus after the render (`setTimeout`): focusing during change detection changed the Material field's state mid-check (NG0100).
- The dropdown arrow (▾) is a CSS `::after`, so it is not part of the button's text or accessible name.
- The delete dialog reuses `confirm-delete-dialog.component.css` from Downloaded files (same look, red Delete), so it has no CSS file of its own.
- Review fixes (2026-12-09), test-first: a finished rename closes only its own field; an add clears the field only when its text is still the name sent; the dropdown shows `Profiles` after a failed read; `initial()` is one character (`toUpperCase`, first code point); R44 counts what the user sees (text elements, so 40 emoji pass) and stores names in composed form (Unicode FormC), so `e` + accent equals the one-piece letter.
- Layout seen in the browser pane with `ng serve`, the profile read stubbed in the page: the running Visual Studio container gave empty replies and was left alone, so `data\udownload.db` is untouched. Top bar `Default ▾` left of the theme switch, menu `✓ Default` / Manage profiles, `/profiles` with three rows, the rename field focused, Escape restores the name; at 375 px the button shows `K ▾` and nothing scrolls sideways. Row 10 against the real API is still open.
- Manual check 2026-12-09 against the dev compose backend (the Visual Studio container's published ports gave empty replies, so it was stopped, as `lessons.md` says), `ng serve`, the browser pane, the real `data\udownload.db`: top bar `Owner`, `Children ▾`; menu `✓ Children` / Manage profiles opens `/profiles`; add `Kids` → 2 profiles; add `kids` → "There is already a profile named Kids", text kept; rename `Kids` → `Youngsters`; Escape keeps the name; delete `Children` after one Cancel → `Youngsters` current, top bar follows, Delete disabled; 375 px: `Y ▾`, no sideways scroll; reload and `docker compose restart utuberest`: the same profile, no migration applied. The database now holds only `Youngsters`.
- Seen, not fixed: the add field's error ("There is already a profile named Kids") stays after unrelated actions such as a rename or delete, until the next add. Harmless; clear it when the text changes if it bothers.
