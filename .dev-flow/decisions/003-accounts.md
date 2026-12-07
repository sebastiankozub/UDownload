# 003: accounts with user and admin roles

Status: accepted
Date: 2026-12-07

## Problem

There is no authentication (`UtubeRest/Program.cs`: `UseAuthorization` is commented out): anyone on the network can search, download and play. Search history needs to know who searched.

## Options

| Option | For | Against |
|---|---|---|
| A. ASP.NET Core Identity, SQLite file in a mounted volume, cookie sign-in | built into .NET, roles and password hashing included, one file to back up | first database in the project |
| B. External identity provider (e.g. Keycloak, authentik) | single sign-on for the homelab | another service to run |
| C. Own user table and tokens | small | security code written by hand |
| Do nothing | | no history |

## Decision

A. Cookie sign-in rather than bearer tokens: the search stream (`EventSource`) and the player (`<video src>`) cannot send an `Authorization` header.

## Not doing

- Self-registration, password reset by email, social sign-in.
- Separate YouTube cookies per user: every search and download keeps using the one `cookies/youtube.txt`.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| The sign-in cookie is not sent from `http://localhost:64100` to `https://localhost:7101` | spike: Angular dev proxy so both share an origin | open |
| An endpoint is left open | test that every endpoint refuses an anonymous request | open |

## Slices

1. `sign-in`: database, first admin from configuration, all endpoints require sign-in.
2. `user-admin`
3. `search-history`

## Answers

1. Only an admin creates accounts.
2. Managing users is the only admin-only action.
3. Downloaded files are shared.
4. An admin cannot see other users' search history.
5. M3 starts after the search and UI milestones.
