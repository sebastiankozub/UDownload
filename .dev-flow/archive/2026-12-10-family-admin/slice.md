# USER-1: family-admin

Status: done
Roadmap: M4, USER-1 `family-admin` (split on 2026-12-09: the API here, the admin screen in USER-8 `users-page`)

## Goal

In `local` mode an admin can, through `/api/Users` (Swagger until USER-8), list the users, create users and admins, disable and enable them, reset their passwords and make or unmake admins; the owner cannot be disabled or lose admin, and every change takes effect on the user's next request.

## Out of scope

- Any screen: the Users page is USER-8 `users-page` (after AUTH-11 `sign-in-page`). Until then, Swagger only.
- Deleting users: no endpoint deletes a user (their profiles and data would need a home first, see USER-4). So "the owner cannot be deleted" holds because nothing deletes.
- Renaming a user or changing their e-mail; changing your own password; e-mail of any kind (decision 003).
- Sign-up and "waiting for access" (AUTH-10), `oidc` (AUTH-3), handing profiles over (USER-4).
- Resetting the owner's password from the app: it comes only from `.env` (R52), which would overwrite it at the next start anyway.

## Domain

Words: User, Login, Owner, Auth mode, Current user, Session cookie (`domain.md`). Changed or new:

- **Session cookie** (changed): no longer fixed when issued. Every request checks it against the stored user: a disabled user, or a password reset since the cookie was issued (the account's security stamp), ends the session (401); the role is the stored one, not the one at sign-in.
- **Disabled user** (new): a user an admin has switched off (`enabled` false on `accounts_user`, mode-independent, so AUTH-10's approval and `oidc` can use it). Cannot sign in (the same 401 as any failed sign-in) and their sessions end. Not the R53 lockout, which ends by itself after 5 minutes.

Rules (to add to `domain.md` when closing):

- R56: `/api/Users` exists only in `local` mode (404 otherwise) and only for admins: a member gets 403, no session 401.
- R57: Creating a user takes a name (1-100 characters after trimming), an e-mail (unique, case ignored), a password of at least 8 characters and a role `admin` or `user`; it adds the user, an account and the login `(local, <account id>)` in one transaction. A taken e-mail is 409, any other invalid field 400 naming it; nothing is created.
- R58: A disabled user cannot sign in (the same 401 as R53) and their sessions end at their next request; enabling them lets them sign in again.
- R59: Resetting a user's password ends their sessions and clears a lockout; the new password follows R57.
- R60: A role change applies from the user's next request, without signing in again.
- R61: The owner cannot be disabled, lose `admin` or get a password from the app: 409, nothing changes.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `none` mode; `local` without a session; `local` signed in as a member | any `/api/Users` endpoint | 404; 401; 403 (R56) | `UsersAccessTests` | [x] |
| 2 | `local`, the owner signed in, a fresh database | `GET /api/Users` | one user: `{ id: OwnerUser.Id, name: "Owner", email: ADMIN_EMAIL, role: "admin", enabled: true, owner: true }`; users are sorted by name | `UsersEndpointTests` | [x] |
| 3 | the owner signed in | `POST /api/Users` `{ name: "Ann", email: "ann@example.com", password: 8 chars, role: "user" }`, then Ann signs in | 201 with Ann (`owner: false`, `enabled: true`); Ann's `me` is her id, `Ann`, not admin; her `GET /api/Profiles` gives her a "Default" profile, none of the owner's (R57) | `UsersEndpointTests` | [x] |
| 4 | Ann exists | create with `ANN@example.com`; with a blank name; a 101-character name; `ann` as e-mail; a 7-character password; role `owner` | 409 for the e-mail; 400 naming the field for the others; still two users and two accounts (R57) | `CreateUserTests` | [x] |
| 5 | the owner signed in | two `POST /api/Users` with the same e-mail at once | one 201, one 409; one user, one account, one login (lessons: rule read and written in one transaction) | `CreateUserTests` | [x] |
| 6 | Ann signed in (her own client) | the owner `PUT /api/Users/{ann}/enabled` `{ enabled: false }`; Ann calls `me`; Ann signs in again; the owner enables her; Ann signs in | 204; 401; 401 with the same body as a wrong password; 204; 200 (R58) | `DisableUserTests` | [x] |
| 7 | Ann signed in, and locked out by 5 wrong passwords in another client | the owner `PUT /api/Users/{ann}/password` `{ password: "new-password" }`; Ann's old session calls `me`; Ann signs in with the old, then the new password | 204; 401; 401, then 200 (lockout cleared) (R59); a 7-character password gets 400 | `ResetPasswordTests` | [x] |
| 8 | Ann signed in as a member | the owner `PUT /api/Users/{ann}/role` `{ role: "admin" }`; Ann, same session, `GET /api/Users`; then back to `user` | 204; 200 and `me` says admin; after the change back, 403 on the same session (R60) | `UserRoleTests` | [x] |
| 9 | Bob is an admin, signed in | Bob disables the owner; makes the owner `user`; sets the owner's password | 409 each; the owner still signs in with the `.env` password and is admin (R61) | `OwnerProtectionTests` | [x] |
| 10 | the owner signed in | enable, role and password on an id that is not a user; role `owner` on Ann | 404; 400 | `UsersEndpointTests` | [x] |

## Approach

1. `Modules/Accounts/AppUser.cs`: `Enabled` (default true), factory for a new user, methods to enable / disable and change role; `AccountsDbContext`: column `enabled`; migration `UserEnabled` in `Modules/Accounts/Migrations`.
2. `Modules/Accounts/UserAdmin.cs` (new, plain service over `AccountsDbContext` and `UserManager`): list, create (R57, `BEGIN IMMEDIATE` as `ProfileStore`), enable, role, password (R58-R61); every change that must end sessions updates the account's security stamp.
3. `Modules/Accounts/LocalSignIn.cs`: refuse a disabled user (R58); put the security stamp in the cookie.
4. `Modules/Accounts/AccountsSetup.cs`: cookie `OnValidatePrincipal` reads the user and account once per request: disabled or stale stamp rejects (401), otherwise the stored role replaces the cookie's (R60).
5. `Modules/Accounts/UsersController.cs` (new): `GET`, `POST /api/Users`, `PUT /api/Users/{id}/enabled`, `/role`, `/password`; `[Authorize(Roles = "admin")]`, 404 outside `local`.
6. Docs: `docs/reference.md` (Users endpoints, session checked per request), `domain.md` (Session cookie, Disabled user, R56-R61), `README.md` (adding family members through Swagger until USER-8), `roadmap.md`.

Tests: `UtubeRest.Tests/Accounts/` (the classes above), with `TestApp.Local` and a helper that creates and signs in a member.

## Manual check

- [x] `docker ps`, then `docker compose -f docker-compose.yml -f docker-compose.dev.yml --env-file .env.dev up --build utuberest` with `AUTH_MODE=local` and the admin lines; Swagger on `http://localhost:5101`: sign in as the owner, `GET /api/Users` shows the owner, create a member.
- [x] In a private window, sign in as the member through Swagger: `/api/Users` gives 403, `/api/Profiles` gives the member's own "Default" profile.
- [x] As the owner, disable the member: the member's next call is 401 and signing in fails; enable, the member signs in again.
- [x] Disabling the owner gives 409.
- [x] Back to `AUTH_MODE=none`: everything works as before, `/api/Users` is 404.

## Notes

- Examples 1-10 and the defaults approved by the user (2026-12-09).
- Implemented 2026-12-09 on `feat/family-admin` (from `master` `a2224bc`, in the main checkout, no worktree). Red first for examples 1, 2, 6-10. Already green when written: example 1's `none` 404 and no-session 401 (no route yet, fallback policy), examples 3-5 (the create code came with example 1, which needs a member) and "making the owner admin changes nothing". Example 5's test fails 3 times out of 3 without the transaction, so it guards the race.
- `UserRules` (plain, R57) checks each field and names it in the 400's `detail`; `UserAdmin` does the changes in one transaction (`BEGIN IMMEDIATE`); `SessionCheck` (cookie `OnValidatePrincipal`) does three small reads per request: the user, their local login, the account's security stamp.
- Every session cookie issued before this slice has no security stamp claim, so after the upgrade everybody signs in once more.
- Disabling and enabling both change the security stamp, so a cookie copied before a disable is not good again after the enable (test `Enabling_DoesNotRevive_ASessionFromBefore`).
- The user list matches logins to accounts in memory: SQLite keeps a Guid as upper-case text and the login key is lower case, so a join in SQL found no e-mail.
- Migration `UserEnabled` adds `enabled` with default `true`, so the owner from before stays enabled.
- `AccountController` unchanged: sign-in refuses a disabled user in `LocalSignIn`.
- Manual check confirmed by the user in dev and production ("everything works", 2026-12-10).
- Review (2026-12-10, `/code-review`): fixed an `ADMIN_EMAIL` that a member already has (the start now stops with a message naming it, `OwnerSeedTests`), e-mails with an apostrophe or non-ASCII letters (Identity's user name now takes any character; whitespace inside an e-mail is refused, `CreateUserTests`), a name longer than its column in UTF-16 (`CreateUserTests`), an Identity refusal of a reset password answering 500 (now a 400 naming the password; no test, no validator refuses after R57's length check) and `.env.local` with plain `docker`. Left: three small reads per request in `SessionCheck`; a disabled user's right password resets their failure count (known gaps 13).
- Also on the branch, separate from the slice: compose reads untracked `.env.local` / `.env.dev.local` after `.env` / `.env.dev`, for `ADMIN_EMAIL` / `ADMIN_PASSWORD` (`de13632`).
- Decisions (user, 2026-12-09): split by layer, the screen in a new USER-8 `users-page` after AUTH-11; changes take effect on the user's next request (per-request check, one SQLite read); a disabled user gets the same 401 as any failed sign-in.
- Defaults I chose (say if any should change): endpoints as in the Approach; `owner: true` in the list so the page can hide its buttons; a non-owner admin may disable or demote themselves (their next request then gets 401 or 403); `enabled` is a column on our user, not Identity's lockout (which stays R53's failure counter); a password reset also clears a lockout.
- AUTH-2's note "revoking sessions comes with USER-1" is settled here: the security stamp in the cookie, checked per request.
- No external behaviour to verify in the container: no `yt-dlp` involved.
- Branch: a new worktree and branch from `master` (`feat/family-admin`) when implementing, not a closed slice's branch.
