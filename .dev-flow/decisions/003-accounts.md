# 003: accounts from an external OIDC provider

Status: proposed (revises the accepted 2026-12-07 version, which chose ASP.NET Core Identity)
Date: 2026-12-08

## Problem

There is no authentication (`UtubeRest/Program.cs`: `UseAuthorization` is commented out): anyone on the network can search, download and play. Search history (A3) and personal folders (decision 004) need to know who the user is.

The homelab may run more self-hosted apps; a sign-in per app means a password store per app.

## Options

| Option | For | Against |
|---|---|---|
| A. ASP.NET Core Identity, SQLite, cookie sign-in (the 2026-12-07 choice) | no extra service, built into .NET | passwords, resets and user admin live in this app; no single sign-on with other apps |
| B. External OIDC provider (Keycloak, or a lighter one: Authentik, Pocket ID, Authelia), backend signs in and issues its own cookie | single sign-on for the homelab; MFA, passkeys, brute-force protection, user admin come with the provider; no passwords here | another service to run (Keycloak: JVM ~0.5-1 GB RAM plus Postgres); needs stable HTTPS hostnames; one more thing to learn |
| C. Reverse proxy forward-auth, the app trusts a `Remote-User` header | no auth code in the app | the app is open to anyone who reaches it around the proxy; the header must be locked down |
| D. Own user table and tokens | small | security code written by hand |
| Do nothing | | no history, no personal folders |

## Decision

B, provider-neutral. The backend talks plain OIDC (authorization code flow with PKCE) and never depends on one provider's API. Keycloak is the first provider to run; any OIDC provider can replace it by changing configuration only.

- **Backend-for-frontend**: `UtubeRest` signs in with `AddOpenIdConnect` and keeps the session in its own `HttpOnly` cookie (`AddCookie`). The browser never holds access tokens. Reason (unchanged from the first version): the search stream (`EventSource`) and the player (`<video src>`) cannot send an `Authorization` header.
- **Every endpoint requires a signed-in user** (fallback authorization policy); a request without the cookie gets 401, and the frontend sends the user to `/api/Account/signin`.
- **User identity** is the token's `sub` claim (stable), with `preferred_username` / `name` shown in the top bar. Our data (search history, folders) is keyed by `sub`.
- **Roles**: `admin` comes from a provider role/group mapped into a claim. No admin screen in this app: users are created, disabled and reset in the provider.
- **Configuration** in an `Oidc` section of `appsettings.json` (authority, client id, client secret from user secrets / environment, scopes, role claim name). Nothing provider-specific in code.
- **Storage**: our own data (history, folders) still needs a database: SQLite file in a mounted volume, as the first version planned, but without user or password tables.

## Not doing

- Self-registration, password reset, social sign-in, MFA in this app: the provider does them.
- Separate YouTube cookies per user: every search and download keeps using the one `cookies/youtube.txt`.
- Running the provider from this repository's compose file in production; a dev provider in `docker-compose` is fine.
- Bearer tokens from the browser.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| The session cookie is not sent from `http://localhost:64100` to `https://localhost:7101` (and the OIDC redirect back fails across origins) | spike: Angular dev proxy so frontend and API share one origin; sign in through a dev Keycloak | open |
| OIDC redirects need hostnames the dev setup lacks | spike above, with Keycloak in `docker-compose` at `localhost:8080`; then a homelab run behind the reverse proxy with real names | open |
| `EventSource` / `<video>` lose the session (cookie not sent, or 302 to the provider instead of 401) | test: an anonymous API request gets 401, never a redirect; by hand: stream and player work after sign-in | open |
| An endpoint is left open | test that every endpoint refuses an anonymous request | open |
| Keycloak is too heavy for the homelab box | measure memory of the dev container; fall back to Pocket ID / Authentik with the same configuration | open |
| Provider down means the app is unusable | accepted: same as any SSO; the cookie keeps signed-in users working until it expires | accepted |

## Slices

Replace the M3 rows in `roadmap.md`:

1. `sign-in`: dev Keycloak in `docker-compose` with a realm export, `Oidc` options, cookie + OIDC sign-in, every endpoint requires sign-in, user name and Sign out in the top bar.
2. `admin-role`: `admin` claim mapped from the provider; nothing admin-only yet besides showing the role (replaces `user-admin`, whose work moves to the provider).
3. `search-history`: SQLite, history keyed by `sub`.

## Answers

1. Accounts are created in the provider by its admin (was: only an admin creates accounts in this app).
2. Managing users happens only in the provider.
3. Downloaded files are shared.
4. An admin cannot see other users' search history.
5. M3 starts after the search and UI milestones.
6. Open: Keycloak, or a lighter provider first (Authentik, Pocket ID)? The code is the same either way.
