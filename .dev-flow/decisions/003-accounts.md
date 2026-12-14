# 003: accounts: three auth modes (none, local, OIDC)

Status: proposed; data ownership and mode changes superseded by `005-users-profiles.md` (revised 2026-12-09: sign-up in `local` through `LOCAL_SIGNUP`, admins create admins, the owner is protected; revised 2026-12-08: three modes picked in `.env`; the earlier revision chose only an external OIDC provider, the 2026-12-07 version only ASP.NET Core Identity)
Date: 2026-12-08

## Problem

There is no authentication (`ReelNest.Api/Program.cs`: `UseAuthorization` is commented out): anyone on the network can search, download and play. Search history (USER-2) and personal folders (decision 004) need to know who the user is.

The homelab may run more self-hosted apps; a sign-in per app means a password store per app. Other installs are one person on a laptop, or a family on one home server with no identity provider.

## Options

| Option | For | Against |
|---|---|---|
| A. ASP.NET Core Identity, SQLite, cookie sign-in (the 2026-12-07 choice) | no extra service, built into .NET | passwords, resets and user admin live in this app; no single sign-on with other apps |
| B. External OIDC provider (Keycloak, or a lighter one: Authentik, Pocket ID, Authelia), backend signs in and issues its own cookie | single sign-on for the homelab; MFA, passkeys, brute-force protection, user admin come with the provider; no passwords here | another service to run (Keycloak: JVM ~0.5-1 GB RAM plus Postgres); needs stable HTTPS hostnames; one more thing to learn |
| C. Reverse proxy forward-auth, the app trusts a `Remote-User` header | no auth code in the app | the app is open to anyone who reaches it around the proxy; the header must be locked down |
| D. Own user table and tokens | small | security code written by hand |
| E. Configurable: no auth, A, or B, picked in `.env` | fits a single user, a family and a homelab with SSO | three code paths to test |
| Do nothing | | no history, no personal folders |

## Decision

E. `AUTH_MODE` in `.env` (mapped to `Auth:Mode`) picks one of:

- **`none`**: personal use. No sign-in, every endpoint open; every request is the implicit admin user, the Owner (decision 005), through the `none` scheme below. Default, and today's behaviour. Keep it on the LAN / VPN.
- **`local`** (option A): simple accounts with passwords for a family. ASP.NET Core Identity in the app's database (decision 005).
  - **Owner**: the first admin, from `ADMIN_EMAIL` / `ADMIN_PASSWORD` in `.env`, created on first start with the Owner's fixed id (decision 005). The owner cannot be deleted, disabled or lose the `admin` role, so there is always an admin.
  - **Admins** create users and other admins, disable and enable them, reset their passwords and make or unmake admins, in this app.
  - **Sign-up** with an e-mail and a password on the sign-in page, set by `LOCAL_SIGNUP` in `.env`: `off`, `approval` (default: the account is created disabled and the user sees "waiting for access" until an admin enables it) or `open` (a new user can use the app at once; only for a trusted network). A sign-up is always a `user`, never an admin.
  - No e-mail is sent: no confirmation link, no password reset by mail; an admin resets passwords.
- **`oidc`** (option B, provider-neutral): plain OIDC (authorization code flow with PKCE), never one provider's API. Authority, client id, secret, scopes and role claim come from `.env`. For a homelab without a provider, a Keycloak service with a realm import starts from the same compose file through a compose profile; any OIDC provider can replace it by configuration only.

The rules below apply to `local` and `oidc`:

- **Backend-for-frontend**: `ReelNest.Api` signs in with `AddOpenIdConnect` and keeps the session in its own `HttpOnly` cookie (`AddCookie`). The browser never holds access tokens. Reason (unchanged from the first version): the search stream (`EventSource`) and the player (`<video src>`) cannot send an `Authorization` header.
- **Every endpoint requires a signed-in user** (fallback authorization policy); a request without the cookie gets 401, and the frontend sends the user to `/api/Account/signin`.
- **User identity** is the token's `sub` claim (stable), with `preferred_username` / `name` shown in the top bar. Since decision 005 `sub` is only a login key: it resolves to our own user, and our data is keyed by user and profile, not by `sub`.
- **User identity** in `local` mode is the Identity user id, put in the same `sub` claim so the rest of the code does not care about the mode.
- **Roles**: `admin` (manages YouTube cookies, deletes files) and `user` (searches, downloads, plays). In `oidc` they come from provider roles or groups mapped into a claim, and users are managed in the provider; an account with neither role can sign in but is refused ("waiting for access"). In `local` they are Identity roles (an admin creates users or admins; a sign-up is a `user`), and the admin screen lives in this app.
- **Configuration** in an `Auth` section of `appsettings.json` (`Mode`, and an `Oidc` subsection: authority, client id, client secret, scopes, role claim name), all overridable from `.env`. Nothing provider-specific in code.
- **Storage**: one database (SQLite from `app-database`, PostgreSQL from `postgres`, decision 005): our own data (profiles and their settings in every mode; users and logins in `local` and `oidc`; history, folders), plus Identity tables in `local` mode.

### One code path for all three modes (added 2026-12-09)

Only the registration of the authentication scheme differs per mode; controllers, queries and the current user are the same code in every mode.

- **`none` scheme**: an `AuthenticationHandler` (`NoneAuthHandler`, Accounts module) that authenticates every request as the Owner: claims `app_user_id` = the Owner's fixed id (`OwnerUser.Id`, a constant; `none` mode has no user row and no login, decision 005), name `Owner`, role `admin`. No cookie, no user tables, nothing to sign out of; the database holds only profiles and their settings.
- **`app_user_id` claim** in every mode, our user id (decision 005), never the login key:
  - `none`: the constant in `NoneAuthHandler`;
  - `local`: added at sign-in by a claims principal factory (`AddClaimsPrincipalFactory`) from the `(local, <Identity id>)` login;
  - `oidc`: added in `OnTokenValidated` from the `(oidc, sub)` login.
  The claim is fixed when the cookie is issued: relinking a login (AUTH-7, AUTH-8) takes effect at the next sign-in.
- **Same in every mode**: the fallback policy (signed-in user required; in `none` always met), `[Authorize(Roles = "admin")]`, and `ICurrentUser` (Accounts module's public interface, decision 006) reading `app_user_id` and the `admin` role from `User`, with no branch on the mode. Other modules filter their data by `ICurrentUser.UserId`, also when loading one row by id.
- **Frontend**: `GET /api/Account/me` answers in every mode; in `none` it returns the Owner and the frontend hides sign-in and sign-out.
- **Rejected**: profiles and data without a user id in `none` mode, filled in at the upgrade (a branch in every query, a data copy per upgrade, against decision 005); signing the Owner in automatically with a real Identity account and cookie (Identity tables and a password in `none` mode for nothing, and sign-out / expired cookie cases).

## Homelab Keycloak setup (example for `oidc`)

The homelab shares one Keycloak between services. Provider configuration only; nothing here goes into the code.

- One realm for the home (for example `home`), not `master`; self-registration on, reachable only from the LAN or VPN. The homelab admin then assigns roles.
- One client per service; for this app `reelnest`, confidential, used by the backend.
- Client roles `user` and `admin` on `reelnest`. Groups such as `family` can grant roles of several services at once.
- A mapper puts the roles in a `roles` claim of the ID token; by default they sit nested under `resource_access`, which ASP.NET Core does not read.
- Services without OIDC support can sit behind `oauth2-proxy`.

## Not doing

- E-mail from this app (sign-up confirmation, password reset by mail), social sign-in, MFA. In `oidc` the provider does them; in `local` the admin resets passwords. Self-registration only through `LOCAL_SIGNUP`.
- Separate YouTube cookies per user: every search and download keeps using the one `cookies/youtube.txt`. (Several cookies switched by the admin for everyone is a different thing, still an idea in `docs/dev/ideas.md`.)
- Bearer tokens from the browser.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| The session cookie is not sent from `http://localhost:64100` to `https://localhost:7101` (and the OIDC redirect back fails across origins) | spike: Angular dev proxy so frontend and API share one origin; sign in through a dev Keycloak | open |
| OIDC redirects need hostnames the dev setup lacks | spike above, with Keycloak in `docker-compose` at `localhost:8080`; then a homelab run behind the reverse proxy with real names | open |
| `EventSource` / `<video>` lose the session (cookie not sent, or 302 to the provider instead of 401) | test: an anonymous API request gets 401, never a redirect; by hand: stream and player work after sign-in | open |
| An endpoint is left open | test that every endpoint refuses an anonymous request | open |
| `none` mode is reached from outside the LAN | accepted: documented in the deployment instructions (D4) | accepted |
| `LOCAL_SIGNUP=open` lets anyone who reaches the app in | default `approval`; `.env.example` says `open` is only for a trusted network; test: with `approval` a new account cannot call any endpoint but `me` until enabled | open |
| The last admin is removed or disabled | the owner cannot be deleted, disabled or lose `admin`; test each of the three on the owner | open |
| A mode-specific bug (a check written for one mode only) | test the authorization rules in each mode | open |
| The `none` scheme is registered in `local` or `oidc` mode, making every request the admin | test: in `local` and `oidc` an anonymous request gets 401 and `NoneAuthHandler` is not registered | open |
| Keycloak is too heavy for the homelab box | measure memory of the dev container; fall back to Pocket ID / Authentik with the same configuration | open |
| Provider down means the app is unusable | accepted: same as any SSO; the cookie keeps signed-in users working until it expires | accepted |

## Slices

In `roadmap.md`, sign-in slices are in M3 (authentication), `family-admin` and `search-history` in M4 (users):

1. `auth-mode`: `Auth:Mode` from `.env` and the VS launch profiles; `none` keeps everything open with the Owner (only in code) as admin through the `none` scheme; `ICurrentUser` and the fallback policy are in place for every mode.
2. `local-sign-in`: Identity in the app's database, cookie sign-in, the owner from `.env` with the Owner's fixed id, every endpoint requires sign-in, user name and Sign out in the top bar.
3. `family-admin`: admin screen to create users and admins, disable and enable them, reset passwords, make or unmake admins (`local` only). Then `local-sign-up`: sign-up as set by `LOCAL_SIGNUP` (since 2026-12-09).
4. `oidc-sign-in`: cookie + OIDC sign-in, `admin` claim mapped from the provider.
5. `bundled-keycloak`: Keycloak service behind a compose profile, realm import, admin from `.env`.
6. `search-history`: history per profile.
7. Since decision 005: `app-database` (was `user-store`), `none-to-oidc`, `local-to-oidc`, `profiles`, `profile-handover`.

## Answers

1. Accounts are created by an admin or by sign-up (`LOCAL_SIGNUP`) in `local` mode, in the provider in `oidc` mode. In `none` mode there are no accounts, only the implicit Owner and their profiles (decision 005).
2. Managing users happens in this app (`local`) or only in the provider (`oidc`).
3. Downloaded files are shared.
4. An admin cannot see other users' search history.
5. M3 starts after the search and UI milestones.
6. The bundled provider is Keycloak; a lighter one (Authentik, Pocket ID) can be used through the same `.env` settings.
7. Default mode: `none`.
8. Changing the mode keeps every user's profiles and data (decision 005).
