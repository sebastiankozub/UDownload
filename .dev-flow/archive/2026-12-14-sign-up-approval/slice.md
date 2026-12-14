# USER-9: sign-up-approval

Status: done
Roadmap: USER-9 `sign-up-approval` (`.dev-flow/roadmap.md`)

## Goal

In `local` mode an admin can tell sign-ups waiting for approval from users an admin disabled, and approve them on the Users page; a waiting user signing in is told they are waiting; and the owner's start takes back an `ADMIN_EMAIL` that only a waiting sign-up holds.

## Out of scope

- Rejecting (removing) a waiting sign-up: it stays waiting until approved. Follow-up for the roadmap / `ideas.md`.
- Telling an admin about new sign-ups (badge, e-mail, notification).
- Users disabled by sign-up before this slice: nothing marks them as waiting, so they stay plain "Disabled" (the migration sets `waiting` false for every row).
- Changing `LOCAL_SIGNUP` itself, `open` or `off` (R67, R68 unchanged apart from the waiting mark).

## Domain

Words: sign-up, sign-up setting, disabled user, owner (`domain.md`). New word **waiting sign-up**: a user created by a sign-up under `approval` and never enabled since; not enabled, like a disabled user, but waiting for an admin rather than switched off by one.

New rule **R69**: a sign-up under `approval` creates the user waiting (and not enabled); enabling a user ends waiting for good; disabling never starts it; an admin's create is never waiting. The user list shows `waiting`. Signing in with the right password to a waiting account answers 403 "Your account is waiting for an admin's approval." (refines R70: a disabled, not waiting, account keeps its message).

Changed: **R52 / R61**: an `ADMIN_EMAIL` held by a waiting sign-up no longer stops the start: the start removes that waiting user, its account and its login, logs a warning, and sets up the owner as usual. Held by anyone else (enabled, disabled, or an admin-made user) it still stops the start.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `LOCAL_SIGNUP=approval` | Eve signs up | the user list shows Eve with `enabled` false and `waiting` true | `SignUpApprovalTests.ASignUpUnderApproval_IsWaiting_AndNotEnabled` | [x] |
| 2 | `LOCAL_SIGNUP=open`; or an admin creates Ada | the user list is read | `waiting` false for both | `SignUpApprovalTests.AnOpenSignUp_AndAnAdminsCreate_AreNotWaiting` | [x] |
| 3 | Eve is waiting | an admin enables her | `enabled` true, `waiting` false; she signs in | `SignUpApprovalTests.Enabling_EndsWaiting_AndTheUserSignsIn` | [x] |
| 4 | Eve was approved (example 3) | an admin disables her | `enabled` false, `waiting` false: plain disabled, never waiting again | `SignUpApprovalTests.Disabling_AnApprovedSignUp_NeverStartsWaiting` | [x] |
| 5 | Eve is waiting | she signs in with the right password | 403 "Your account is waiting for an admin's approval."; with a wrong password still R53's 401 | `SignInEndpointTests.AWaitingSignUp_WithTheRightPassword_Gets403_SayingItWaits` | [x] |
| 6 | Dan, made by an admin, is disabled | he signs in with the right password | still 403 "This account is not enabled. Ask an admin." | `SignInEndpointTests.ADisabledAccount_WithTheRightPassword_Gets403` (the R70 test, its sign-up half moved to example 5) | [x] |
| 7 | Eve signed up as `boss@udownload.test` and is waiting; `.env` sets `ADMIN_EMAIL=boss@udownload.test` | the API starts | the start succeeds: Eve's user, account and login are gone, the owner signs in with that e-mail and `ADMIN_PASSWORD` | `OwnerSeedTests.AnEmailAWaitingSignUpHas_IsTakenByTheOwner_AndTheSignUpIsRemoved` | [x] |
| 8 | the e-mail is held by an enabled sign-up, a disabled one that was approved before, or an admin-made user | the API starts | still stops with the R61 message; nothing removed | `OwnerSeedTests.AnEmailAMemberHas_StopsTheStart_NamingAdminEmail`, `AnEmailASignUpNotWaitingHas_StopsTheStart` | [x] |
| 9 | the Users page lists waiting Eve and disabled Dan | it renders | Eve: "Waiting for approval" and an Approve button (no confirmation); Dan: "Disabled" and Enable as today | `users.component.spec` ("approving a sign-up (USER-9)") | [x] |
| 10 | Eve is waiting | she signs in on the sign-in page | the page shows the API's waiting message, password field cleared | `sign-in.component.spec` ("USER-9 example 10") | [x] |

Examples 1-8 are API tests; 9-10 frontend specs; the whole flow is also a manual check.

## Approach

1. `UtubeRest/Modules/Accounts/AppUser.cs`: `Waiting` (default false); `New(..., waiting)`; `SetEnabled(true)` clears it.
2. Migration `SignUpWaiting` (`accounts_user.waiting`, default false) in `Modules/Accounts/Migrations/`.
3. `UserAdmin.cs`: `SignUpAsync` creates waiting when not enabled; `UserView` gains `Waiting`.
4. `LocalSignIn.cs` / `AccountController.cs` (`signin`): `SignInCheck` tells waiting from disabled; the two 403 messages.
5. `OwnerSeed.cs`: a holder of `ADMIN_EMAIL` that is a waiting user is removed (user, login, account) inside the existing transaction, with a warning log.
6. Tests: `UtubeRest.Tests/Accounts/SignUpTests.cs`, `CreateUserTests.cs`, new `SignUpApprovalTests.cs`, `SignInEndpointTests.cs`, `OwnerSeedTests.cs`.
7. Frontend: `UtubeFront/src/app/service/utube.service.ts` (`waiting` on the user), `users/users.component.html|ts|css` (mark and Approve), `sign-in/sign-in.component.ts` (show the 403's detail), specs.
8. Docs: `domain.md` (word, R69, R52/R61/R70), `docs/dev/reference.md` (`waiting` in `/api/Users`, signin 403), `docs/user/using.md` (Users page, sign-up wait).

## Manual check

Run B (`local`, `LOCAL_SIGNUP=approval`), private windows, as in `docs/dev/manual-checks.md` section 4.

- [x] Sign up as `Gus`. Sign in as Gus: "Your account is waiting for an admin's approval."
- [x] As the owner, Users: Gus shows "Waiting for approval" and Approve; another user disabled by the admin shows "Disabled" and Enable. Approve Gus: no confirmation, the row becomes a plain enabled member; Gus signs in.
- [x] Disable Gus: "Disabled", not waiting. His sign-in: "This account is not enabled. Ask an admin."
- [x] Sign up as `Hank` with e-mail `new-owner@udownload.test`; stop B, set `ADMIN_EMAIL=new-owner@udownload.test` in `.env.dev.local`, start B: it starts, the log warns about the removed sign-up, the owner signs in with that e-mail; Hank is gone from Users. Set `ADMIN_EMAIL` back.
- [x] Phone width (375 x 812): the Users row with "Waiting for approval" and Approve fits.

2026-12-14, all passed in run B (`local`, `approval`) on a throwaway `ENV_FILE` and `DATA_DIR` (the real `data\udownload.db` untouched); Dan (made by the admin, then disabled) stood for "another user disabled". Sign-ins after the first through the API. Hank's start logged `ADMIN_EMAIL new-owner@udownload.test was held by Hank, a sign-up waiting for approval: removed it`; his old password then gets 401. At 375 px the page has no sideways scroll.

## Notes

- 2026-12-14, decisions with the user: the owner's takeover removes the waiting sign-up (it never signed in, so it has no profiles or data); approve only, no reject in this slice.
- A waiting user has no profiles: profiles are made on first read (USER-3), which needs a session. So removing one in `OwnerSeed` touches only the Accounts module.
- No `yt-dlp` or other external behaviour involved.
- Example 10 passed at once: the sign-in page already shows the 403's `detail`; only the API's message changed.
- Example 2's create half and 4 passed at once in red (nothing was waiting yet); they guard the rule once waiting exists.
- `AppUser.New` lost its `enabled` parameter: an admin's create is always enabled, a sign-up under `approval` is `AppUser.WaitingSignUp`.
- Migration `20261214001012_SignUpWaiting`: adds `accounts_user.waiting`, default false (nothing dropped).
- Close review (2026-12-14, nits only): the sign-up confirmation now says "Your account was created. It is waiting for an admin's approval." (was "An admin has to enable it ..."); `OwnerSeed`'s warning names the user's id, not the self-chosen name (names may hold line breaks). The loud badge colour went to known gaps.
- Follow-ups in `docs/dev/ideas.md` (Users): reject a waiting sign-up; tell admins that sign-ups wait.
