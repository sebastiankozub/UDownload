# 005: users, logins and profiles; changing the auth mode keeps the data

Status: accepted
Date: 2026-12-09

## Problem

Decision 003 keys our data (history, folders) by the sign-in's `sub` claim and does not migrate data when the auth mode changes. The owner wants:

- **profiles**: several per user, each with its own UI theme and media library, also in `none` mode;
- **upgrades without loss**: `none` → `local`, `none` → `oidc` and `local` → `oidc` (Keycloak), with the admin keeping their profiles and every member keeping theirs;
- prebuilt images: the mode and its settings stay in `.env` / `config/appsettings.json` on the host, never in the image.

## Options

| Option | For | Against |
|---|---|---|
| A. Key data by `sub` (003 as written) | simple | `sub` changes with the mode: an upgrade orphans every row |
| B. Own user table; each mode adds a login to a user; data keyed by user and profile | mode change = add a login row, nothing copied | one more table and a lookup per request |
| C. Copy data to new keys during an upgrade | no extra table | a migration per mode pair, easy to get wrong |

## Decision

B.

- **User** (`app_user`): id (uuid), display name, role (`admin` / `user`; a "member" is a user with the role `user`). Never deleted by a mode change. One account is one user: "account" is the sign-in side's word (an Identity account in `local`, a provider account in `oidc`), "user" ours. `none` has no accounts, only the Owner.
- **Cardinality**: account 1 : 1 user; user 1 : many profiles; profile belongs to exactly one user. A user has at most one login per provider. An upgrade adds a login and never removes the old one (the Owner keeps `(none, owner)` beside its new `(local, id)`), so switching the mode back still finds the same user; only the login of the current mode is used. Several logins are never several accounts.
- **Login** (`user_login`): `(provider, key)` → user, provider `none`, `local` (Identity user id) or `oidc` (`sub`). Signing in resolves the login to a user; the rest of the code sees only user id and profile id, never the mode.
- **Owner**: in `none` mode the app creates on first start one admin user "Owner" with the login `(none, owner)` and a default profile.
- **Profile** (`profile`): id, user id, name, theme. The theme (UI-7), the media library (decision 004) and the search history (USER-2) belong to a profile. The current profile is picked in a profile picker and kept per browser (cookie). In `none` mode profiles separate settings for convenience; anyone on the network can pick any of them.
- **Upgrades**:
  - `none` → `local` (AUTH-6): on start, if the Owner has no local login, create the Identity account from `ADMIN_EMAIL` / `ADMIN_PASSWORD` and add `(local, id)` to the Owner.
  - `none` → `oidc` (AUTH-7): the first sign-in whose verified email matches `ADMIN_EMAIL` (or that has the admin role) gets `(oidc, sub)` added to the Owner.
  - `local` → `oidc` (AUTH-8): a one-time command `migrate-to-keycloak` copies Identity users (email, enabled, roles, PBKDF2 password hash) into Keycloak through its admin API and, in the same database transaction, adds `(oidc, <keycloak id>)` to each user (the `local` login and the Identity tables stay). Users that exist in Keycloak are skipped, so it can run again. A hash Keycloak cannot verify: the user is created with "update password" required. Other providers: link by verified email.
  - Handing a profile to a member (USER-4) changes its user id.
- **Database**, picked in `.env` at `docker compose up`:
  - `none` and `local`: SQLite (default, a file in `data/`) or PostgreSQL (`DB_PROVIDER=postgres` and `COMPOSE_PROFILES=postgres`, which starts the `postgres` service).
  - `oidc`: PostgreSQL only. The bundled Keycloak (`COMPOSE_PROFILES=postgres,keycloak`) uses its own database on the same server.
  - Optional services use compose profiles; `utuberest` waits for `postgres` with `depends_on: required: false` (Docker Compose 2.20 or newer).
  - EF Core with both providers: two migration sets, tests run on both. The API stops with a clear error when `DB_PROVIDER` and the running services disagree, or when `AUTH_MODE=oidc` without PostgreSQL.
  - Moving from SQLite to PostgreSQL (needed before `local` → `oidc`) is a one-time copy command.
- **Settings** stay in `.env` / `config/appsettings.json`; prebuilt images read them at start.

## Not doing

- Changing the auth mode from inside the app (settings page with a test sign-in and a fallback). Parked in `docs/IDEAS.md` until an install without file access is real.
- Protecting profiles in `none` mode (PIN).

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| Keycloak does not verify imported Identity hashes (derived key length 32 bytes; SHA256 with 10,000 or SHA512 with 100,000 iterations) | spike in a Keycloak container before AUTH-8: import a user with a known password, sign in | open |
| A login is linked to the wrong user (email not verified by the provider) | AUTH-7 / AUTH-8 link only on `email_verified`; test with an unverified email | open |
| The migration stops half way | test: a failing Keycloak call rolls back the added logins; a second run skips imported users | open |
| A query or migration works on one provider only | run the repository tests on SQLite and PostgreSQL | open |
| A profile of one user is picked by another in `local` / `oidc` | test every profile endpoint with a second user | open |

## Slices

In `roadmap.md`: AUTH-5 `user-store` (first in M3), AUTH-6 `none-to-local`, AUTH-7 `none-to-oidc`, AUTH-8 `local-to-oidc`; USER-3 `profiles` (first in M4), USER-4 `profile-handover`; USER-2 and UI-7 per profile.
