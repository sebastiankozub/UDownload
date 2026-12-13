# local-sign-up: sign up in local mode

Status: done (2026-12-14)
Roadmap: AUTH-10 `local-sign-up`

## Goal

In `local` mode a person can create their own account (name, e-mail, password) on the sign-in page, as `LOCAL_SIGNUP` in `.env` allows: `off`, `approval` (default: the account is created disabled until an admin enables it on the Users page) or `open` (signed in at once).

## Out of scope

- Any e-mail from the app: no confirmation link, no password reset by mail (decision 003).
- Rejecting or deleting a waiting sign-up: there is no delete-user yet; an admin leaves it disabled.
- Rate limiting or CAPTCHA against mass sign-ups; `open` is for a trusted network only (`.env.example` says so).
- Signing up as admin: a sign-up is always a `user` (decision 003); an admin can make them admin afterwards.
- `none` and `oidc` modes: no sign-up there.
- Telling waiting sign-ups apart from users an admin disabled (a "waiting" state, Approve on the Users page): USER-9 `sign-up-approval`, split on 2026-12-11. Here a sign-up under `approval` is simply a disabled user.
- A badge or count of waiting sign-ups in the menu or top bar.

## Domain

User, member, admin, owner, disabled user, session cookie, sign-in page (`domain.md`). New words: **sign-up**, **sign-up setting** (added to `domain.md`). New rules R67, R68, R70, R71 (R69 is kept for USER-9). Changed: R55 (also sign-up and the sign-up setting are open without a session) and R58 (a disabled user with the right password learns why; see example 6).

- **R67**: `LOCAL_SIGNUP` (`Auth:SignUp`) is `off`, `approval` or `open`; missing or blank is `approval`; case and surrounding spaces do not matter; anything else stops the start with a message. Read only in `local` mode.
- **R68**: A sign-up takes a name, an e-mail and a password under R57, always gets the role `user` (a `role` sent along is ignored), and is refused (403) when the setting is `off`. With `approval` the user is created disabled, with no session; with `open` enabled, and the session cookie is set.
- **R70**: Signing in with the right password to a disabled account answers 403 "This account is not enabled. Ask an admin."; every other failure stays R53's one 401. A locked account stays 401 even with the right password.
- **R71**: The sign-in page offers sign-up only when `Account/signup` answers `approval` or `open`.

## Examples = tests

| # | Given | When | Then | Test | Done |
|---|---|---|---|---|---|
| 1 | `local` mode; `LOCAL_SIGNUP` missing, blank, ` Open `, `off`, `APPROVAL`, `maybe` | the API starts | `approval`, `approval`, `open`, `off`, `approval`; `maybe` stops the start with "Unknown LOCAL_SIGNUP 'maybe'; use off, approval or open" (R67) | `SignUpSettingTests` | [x] |
| 2 | `local` with each setting; `none` mode | `GET Account/signup` without a session; with `off`, `POST Account/signup` | `{ signUp: "off" \| "approval" \| "open" }`; `none`: 404 for both; `off` POST: 403 "Sign-up is off", nothing created (R55, R68) | `SignUpEndpointTests` | [x] |
| 3 | `approval` | `POST Account/signup { name: " Eve ", email: "Eve@x.org", password: "12345678", role: "admin" }` | 201 `{ enabled: false }`; no session cookie; `Users` lists Eve, role `user`, enabled false; `Account/me` stays 401 (R68) | `SignUpEndpointTests` | [x] |
| 4 | `open` | the same sign-up | 201 `{ enabled: true }` and the session cookie; `Account/me` answers Eve, not admin; `Users` lists her enabled (R68) | `SignUpEndpointTests` | [x] |
| 5 | `approval` or `open`; Bob has `bob@x.org` | sign up with an empty name, an e-mail with a space, a 7-character password; with `BOB@x.org`; two sign-ups of one new e-mail at once | 400 naming the field; 409 "email: Another user has this e-mail"; one 201 and one 409; nothing else created (R57, R68) | `SignUpTests` | [x] |
| 6 | Eve signed up under `approval`; Cy disabled by an admin; Bob locked after 5 failures | each signs in with the right password; Eve and Cy with a wrong one | Eve and Cy 403 "This account is not enabled. Ask an admin."; Bob 401; wrong passwords 401 "Wrong e-mail or password" as before (R70) | `SignInEndpointTests`, `DisableUserTests` | [x] |
| 7 | `Account/signup` answers `approval` or `open`; `off`; 404; fails | the sign-in page shows | "Create an account" under the sign-in form only for `approval` / `open`; clicking it swaps in a sign-up form (name, e-mail, password, cursor on name) with "Back to sign in"; Create account off while a field is empty or the call runs (R71) | `sign-in.component.spec.ts` | [x] |
| 8 | the sign-up form filled | Create account: 201 not enabled; 201 enabled; 400 / 403 / 409; 500 or no answer | not enabled: the form is replaced by "Your account was created. An admin has to enable it before you can sign in." with Back to sign in; enabled: `Account/me`, then the return address loads afresh, as after a sign-in (R64); 400/403/409: the API's `detail`, every field kept; other: "Cannot sign up now. Try again later." | `sign-in.component.spec.ts` | [x] |
| 9 | the sign-in form | Sign in answers 403 with a `detail` | the `detail` is shown, the password cleared (R70) | `sign-in.component.spec.ts` | [x] |

## Approach

Backend (`UtubeRest/Modules/Accounts/`):

1. `AccountsSetup.cs`: `AuthSettings` gets `SignUp` (enum `SignUpMode`), read with `AuthModeSetting.Setting(configuration, "Auth:SignUp", "LOCAL_SIGNUP")` in `local` mode only (ex. 1).
2. `AppUser.cs`: `New(name, role, enabled)`; no migration (`enabled` exists).
3. `UserAdmin.cs`: the create transaction shared by admin create and sign-up (a private method taking `enabled`) (ex. 3-5).
4. `LocalSignIn.cs`: `Check` returns a result telling refused (401) and disabled (403) apart from the principal; the password is checked before enabled, a locked account first (ex. 6).
5. `AccountController.cs`: `GET signup` and `POST signup` (`[AllowAnonymous]`, 404 outside `local`); `signin` maps the 403s (ex. 2-6).
6. Tests in `UtubeRest.Tests/Accounts/`: new `SignUpSettingTests`, `SignUpEndpointTests`, `SignUpTests`; additions to `SignInEndpointTests`, `DisableUserTests` (R58's 401 for a disabled user becomes R70's 403); `TestApp` needs a way to set `Auth:SignUp`.
7. `.env.example` / `.env`: a commented `LOCAL_SIGNUP=approval` under Sign-in, saying `open` is only for a trusted network; it reaches the API through `env_file` like `ADMIN_EMAIL`; fix the stale "The sign-in page comes later" line.

Frontend (`UtubeFront/src/app/`):

8. `service/utube.service.ts`: `getSignUp()`, `signUp(name, email, password)`.
9. `sign-in/sign-in.component.*`: the sign-up form on the same page (a `mode` switch, no new route), the 403 on sign-in (ex. 7-9).
10. `docs/dev/reference.md` (`Account/signup`, the sign-in page, `LOCAL_SIGNUP`, the 403 on `signin`), `README.md` if it lists the settings; `domain.md` rules R55, R58, R67, R68, R70, R71 to tested.

## Manual check

- [ ] Dev, `local`, `LOCAL_SIGNUP` unset: the sign-in page shows "Create an account"; sign up as Eve: the "admin has to enable it" message; signing in as Eve says not enabled.
- [ ] As the owner: Users shows Eve "Disabled"; Enable: Eve signs in (private window).
- [ ] `LOCAL_SIGNUP=open`: sign up as Fay lands on Home signed in as Fay, no Users link.
- [ ] `LOCAL_SIGNUP=off`: no "Create an account"; a `POST Account/signup` by curl gets 403.
- [ ] `LOCAL_SIGNUP=maybe`: the API stops with the message.
- [ ] Production compose (`docker compose up -d`, `.env.local` with `AUTH_MODE=local` and `LOCAL_SIGNUP`): sign-up through the proxy works (lesson: both modes).
- [ ] Phone width: the sign-up form fits.

## Notes

- 2026-12-11, decided with the user: a disabled account with the right password is told why (403, R70; changes R58's single 401); `open` signs the new user in at once. A waiting state with Approve on the Users page was first in, then split out as USER-9 `sign-up-approval` (examples, migration); until then one 403 message serves waiting and disabled accounts.
- A taken e-mail at sign-up answers 409 as for an admin (R57): it tells a stranger that the e-mail has an account. Accepted for a family app; `off` / `approval` limit who gets in.
- 2026-12-12, code review: an open sign-up now gets its session from the user just created (no second sign-in check); switching forms clears the password and is off while a call runs; an open sign-up whose session the browser did not keep goes to the sign-in form. A sign-up can hold an e-mail the owner later puts in `ADMIN_EMAIL` (the start then stops): deferred to USER-9 with the user.
- No `yt-dlp` or container behaviour involved. `LOCAL_SIGNUP` reaches the container through `env_file` (as `ADMIN_EMAIL`, checked in `docker-compose.yml`), so no compose change and nothing new for `EnvExampleTests` to require; still listed in `.env.example`.
- Closed on 2026-12-14 at the user's request with the manual check not done: none of its seven boxes was confirmed. Automated checks green at close (521 backend, 262 frontend tests, both builds). The checks wait, with commands, in `docs/dev/manual-checks.md` (S1-S7).
