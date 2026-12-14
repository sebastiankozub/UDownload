# Install

The app runs in two containers built from the source on your machine: `api` (the API with `yt-dlp`, `ffmpeg` and Node.js) and `web` (the web page, and the proxy to the API), shown by Docker as `reelnest-api-1` and `reelnest-web-1`.

Keep it on your own network or behind a VPN (WireGuard, Tailscale). Don't expose it to the internet: it uses your YouTube cookies, and by default it has no sign-in.

Commands work in PowerShell (Windows) and in a Linux shell unless said otherwise. Run them in the repository folder.

## 1. Requirements

- **Linux:** Docker Engine with the Compose and Buildx plugins, and git. Your user must be able to run `docker` (member of the `docker` group), or put `sudo` before the commands.
- **Windows:** Docker Desktop (running, Linux containers) and git.
- Internet access for the build.

## 2. Get the code

```powershell
git clone https://github.com/sebastiankozub/ReelNest.git
```

```powershell
cd ReelNest
```

## 3. Settings (optional)

The defaults work. Ports, folders, sign-in and the folder owner on Linux are set in `.env`: see [settings](settings.md). Decide on these before the first start:

- **Linux:** `PUID` and `PGID`, so the files belong to you.
- **Other devices over HTTPS:** `CERT_HOSTS`, so the generated certificate names your server.
- **Sign-in:** `AUTH_MODE=local` and the owner's e-mail and password, if more than your own household's trusted devices reach the app.

## 4. YouTube cookies (optional)

YouTube often refuses requests without them. Export them as described in [cookies](cookies.md) and save the file as `cookies/youtube.txt`. It can be added or replaced while the app runs.

## 5. Start

```powershell
docker compose up -d --build
```

The first build takes several minutes. The containers start again after a reboot. No Compose? See [without Compose](without-compose.md).

## 6. Check

- Open `http://<server>:64200` or `https://<server>:64243` (`<server>` is `localhost` on the same machine, otherwise the server's address). With `BASE_PATH=/reelnest` add the path: `http://<server>:64200/reelnest/`.
- HTTPS uses a self-signed certificate made on first start, so the browser warns. To use your own, see [settings](settings.md#https-certificate).
- With `AUTH_MODE=local`, sign in with `ADMIN_EMAIL` and `ADMIN_PASSWORD`.
- Search for something. Results mean the API, `yt-dlp` and the cookies work. Nothing found, or an error: [troubleshooting](troubleshooting.md).

Next: [using the app](using.md). Keep it current: [update and back up](update.md).

## Day to day

| To | Run |
|---|---|
| see the API log | `docker compose logs -f api` |
| see the proxy log | `docker compose logs -f web` |
| stop and remove the containers (your files stay) | `docker compose down` |
| start, or apply changes in `.env` / `.env.local` | `docker compose up -d` |
| apply changes in `config/appsettings.json` | `docker compose restart api` |
| see the `yt-dlp` version | `docker compose exec api yt-dlp --version` |
