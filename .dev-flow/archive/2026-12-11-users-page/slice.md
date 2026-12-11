# USER-8: users-page

Status: done (2026-12-11)
Roadmap: USER-8 `users-page` (M3), branch `feat/users-page`

## Goal

In `local` mode an admin manages the family's users on a Users page: the list with role and enabled, create, disable and enable, reset password, make or remove admin, with no button that would change the owner or lock the admin out.

## Out of scope

- Deleting users (no endpoint), renaming a user or changing their e-mail.
- Sign-up and approving sign-ups (AUTH-10); the page just shows disabled users.
- Changing the owner's password (only `ADMIN_PASSWORD` in `.env`, R52).
- Any backend change: `/api/Users` (USER-1) stays as it is.
- Seeing other users' profiles.

## Domain

User, member, admin, owner, disabled user, current user (`domain.md`). Rules used: R56 (local + admin only), R57 (create), R58 (disable), R59 (reset password), R60 (role), R61 (owner protected). New:

- **R65**: The Users link shows in the page menu only for an admin in `local` mode; the page offers no change the API refuses for the owner (Disable, Remove admin, Reset password), and on the admin's own row neither Disable nor Remove admin, so an admin cannot lock themselves out from the page.
- **R66**: Disable and Remove admin ask for confirmation first; Enable, Make admin and Reset password go through directly. After every change, done or refused, the list is read again (as R49 for profiles).

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `Account/me` says `local` + admin; or `local` member; or `none` mode; or the call fails | the top bar shows | "Users" (`/users`) in the page links / phone menu only for the `local` admin (R65) | `app.component.spec.ts` | [x] |
| 2 | `GET Users` answers Ann (admin, owner), Bob (user, enabled), Cy (user, disabled); signed in as Ann | `/users` opens | rows by name with e-mail, role, "Disabled" for Cy, "Owner" for Ann; bottom bar "3 users" | `users.component.spec.ts` | [x] |
| 3 | the list above, signed in as Dee (admin, not owner, own row in the list) | the rows show | Ann's row has no Disable, Remove admin or Reset password; Dee's row has Reset password but no Disable or Remove admin; Bob has Disable, Make admin, Reset password; Cy has Enable (R65) | `users.component.spec.ts` | [x] |
| 4 | `GET Users` answers 403; 404; 500 or no answer | `/users` opens | "Only admins can manage users."; "Users exist only in local mode."; "Could not load the users." with Retry in the bottom bar | `users.component.spec.ts` | [x] |
| 5 | the create form, any of name, e-mail, password empty | the user looks at it | Create disabled; role defaults to `user` | `users.component.spec.ts` | [x] |
| 6 | name ` Eve `, e-mail, password, role admin | Create | `POST Users { name: "Eve", email, password, role: "admin" }`; on 201 the form is emptied and the list read again; Create disabled while the call runs | `users.component.spec.ts` | [x] |
| 7 | a taken e-mail (409) or a refused field (400, e.g. `password: at least 8 characters`) | Create | the API's `detail` shown at the form, every field kept, list read again | `users.component.spec.ts` | [x] |
| 8 | Bob enabled; Cy disabled | Disable Bob, then confirm / cancel; Enable Cy | confirm: `PUT Users/{bob}/enabled { enabled: false }`; cancel: nothing sent; Enable: `PUT ... { enabled: true }` without a dialog; list read again after each call (R66) | `users.component.spec.ts` | [x] |
| 9 | Bob user; Dee's colleague Fay admin | Make admin Bob; Remove admin Fay, confirm / cancel | `PUT Users/{bob}/role { role: "admin" }` directly; for Fay a dialog, then `{ role: "user" }` or nothing (R66) | `users.component.spec.ts` | [x] |
| 10 | Bob's row | Reset password: a password field opens in the row (Escape closes); type 8+ characters, Save | `PUT Users/{bob}/password { password }`; 204: field closes, "Bob's password was reset; they are signed out."; 400: `detail` in the field, field kept open | `users.component.spec.ts` | [x] |
| 11 | any change answers 404, 409 or 500 | it returns | 404 "This user no longer exists.", 409 the API's `detail`, other "Could not change Bob."; list read again | `users.component.spec.ts` | [x] |

## Approach

1. `UtubeFront/src/app/service/utube.service.ts`: `AppUser` type and `getUsers`, `createUser`, `setUserEnabled`, `setUserRole`, `resetUserPassword`.
2. `UtubeFront/src/app/users/`: `users.component.{ts,html,css,spec.ts}` on the `ProfilesComponent` pattern (bottom bar portal, inline field for the password as for rename, `refusal()` for problem details); `confirm-user-change-dialog.component.*` on `ConfirmDeleteProfileDialogComponent`. The current user's id from `getMe()` for the own-row rule.
3. `app-routing.module.ts`: `{ path: 'users', component: UsersComponent }`; `app.module.ts`: declare the components.
4. `app.component.ts/.html` + spec: add `{ path: '/users', label: 'Users' }` to the page links when `Account/me` is a `local` admin (example 1).
5. `docs/reference.md` (frontend routes and screens, the Users section's "until then, Swagger"), `README.md` if it lists screens; `domain.md` R65, R66.

## Manual check

- [x] Dev, `local` mode, as the owner: Users in the menu; the list shows the owner with no change buttons.
- [x] Create a member Bob; sign in as Bob in a private window: no Users link, `/users` says only admins.
- [x] Disable Bob (confirm): Bob's next click lands on the sign-in page and he cannot sign in; Enable: he can again.
- [x] Reset Bob's password: his session ends, the new password works.
- [x] Make Bob admin: his next page load shows Users; his own row has no Disable or Remove admin. Remove admin from him (confirm): his Users page says only admins on the next load.
- [x] `none` mode: no Users link; `/users` says users exist only in local mode.
- [x] Phone width: rows and the create form fit; Users in the phone menu.

## Notes

- 2026-12-10: own row hides Disable and Remove admin; Disable and Remove admin confirm, the rest goes directly (decided with the user).
- No `yt-dlp` or container behaviour involved; the API is USER-1's, already tested (`UsersEndpointTests` and others).
- Page access is not guarded in the router: the API's 403 / 404 drive the message (example 4), the link is only hidden (example 1).
- 2026-12-11: manual checks done in dev (`ng serve` + the dev API) on a throwaway database with test users: the owner and an admin in the browser; Bob's side of disable, reset password and remove admin through his session with curl (401 / 401 / 403 on his next request, as the page and the 401 interceptor expect).
- Review fixes at the close: a failed `Account/me` now says "Could not tell who is signed in." with Retry (it left every row without buttons, silently); losing access clears the page's messages; `refusal()` moved to `refusal.ts`, shared with `ProfilesComponent`.
