# UDownload in a homelab

Working notes for discussion. Nothing here is decided or planned as a slice yet.

## Goal

One UDownload instance and one common storage in the home network, used by several people from several devices, including starting a download while away (work, a coffee shop).

## What already works well

- Less effort to find a specific video or music: a plain, sortable, filterable list.
- No adverts, feed or recommendations in the search pages, so better focus.
- Easier to find valuable channels and playlists than in YouTube clients.

## Uses at home

- Research before watching (repair, recipes, courses).
- Music: find a specific version, take only the audio.
- Offline library for travel or weak internet.
- Kitchen, workshop, gym: download beforehand, play without interruptions.
- Kids: an adult picks and downloads (the app does not yet restrict what a child can open).
- One person collects, others play. The download folder could also be served by Jellyfin or a NAS share.

## 1. Network: one storage, many devices

The storage is already common: it lives on the server. The problem is the address. The frontend calls `https://localhost:7101/api`, and `localhost` means "the device the browser runs on". A phone opening the page would call itself, not the server.

To change:

- One address for the page and the API through a reverse proxy; the frontend calls the relative `/api` (`utube.service.ts`, `environments/environment.ts`).
- Serve the built frontend from a container instead of `ng serve`.
- A certificate the household devices trust, in place of the Visual Studio dev certificate.
- CORS in `Program.cs` allows only localhost origins; with one address it is not needed in production.

## 2. Accounts

Idea: Keycloak, shared with other homelab services. Anyone can register; the homelab admin then assigns roles.

Protocol: OpenID Connect (who the user is), which is built on OAuth 2.0 (what a client may access). Flow: Authorization Code with PKCE.

Proposed Keycloak setup:

- One realm for the home (for example `home`), not `master`; user self-registration on.
- One client per service. For this app: `udownload`, confidential, used by the backend.
- Client roles `user` and `admin` on `udownload` (the "udownload-user" / "udownload-admin" idea). Groups such as `family` can grant roles of several services at once.
- A new account has no role, so it can sign in but UDownload refuses it ("waiting for access").
- Add a mapper that puts the roles in a `roles` claim in the ID token; by default they sit nested under `resource_access` and ASP.NET Core does not read them.
- ASP.NET Core: OpenID Connect plus cookie authentication, with one policy per role. Angular only asks the backend who is signed in; no tokens in the browser.
- Services without OIDC support can sit behind `oauth2-proxy`.

- Keycloak: well documented with ASP.NET Core and Angular, roles built in, worth it if other homelab services will use it too. Heaviest of the options.
- Lighter alternatives: Authentik, Authelia, Pocket ID (passkeys).
- Whichever is chosen, the app should speak plain OpenID Connect so the provider can be swapped.
- Design point: `EventSource` (search streams) and `<video src>` (player) cannot send an `Authorization` header. Sign-in handled by the backend with a session cookie avoids this.
- What the roles allow: `admin` (cookies, delete anything), `user` (search, download, play). Users themselves are managed in Keycloak, not in UDownload.

## 3. Access from outside

- A VPN (Tailscale or WireGuard) rather than opening the app to the internet.
- A work computer may not allow a VPN client; a phone usually works.
- Useful with it: download status, so a job started away can be checked.

## 4. Several YouTube cookies

Idea: keep several cookie files, managed and switched from an admin account.

Experiment first: does another user's cookie add videos to results?

- Run the same query with cookie A, cookie B and no cookie.
- Repeat each several times: results vary between runs anyway.
- Compare sets of video ids: what appears only with one cookie, every time?
- Try search, channel and playlist separately.

To keep in mind:

- A cookie file is a login to that account: admin only, never shown or downloadable, only with the owner's consent.
- Accounts used with `yt-dlp` can be limited or banned; prefer spare accounts.
- `yt-dlp` writes refreshed cookies back, so each file must be writable and parallel jobs on one file need care.

## 5. Library (after accounts and files)

Delete, tagging, custom folders.

Decided in discussion:

- Everyone sees all files and all downloads.
- Only `admin` deletes files.
- Everyone can create their own library.

Two pages:

- **Downloaded files**: as now, every file in the common storage.
- **Libraries** (new): the users' names, folders and playlists.

- Libraries hold links to files, not real folders or copies on disk.

How links work:

- A library entry points to a file and does not copy or move it. One file can be in many libraries and takes disk space once.
- Proposed, not yet confirmed: everyone sees all libraries, only the owner changes theirs.
- Removing an entry never deletes the file.
- When `admin` deletes a file, entries pointing to it are removed or marked as missing.
- Libraries and "who downloaded it" need a small database (SQLite is enough), in a mounted volume.

## Possible order

1. One address on the LAN.
2. Accounts and roles.
3. VPN access and download status.
4. Delete, tagging, custom folders.
5. Several cookies (the experiment can run at any time).

## Use limits

Experimental, personal use. Downloading can go against YouTube's terms and copyright rules.
