# Install, configure and update

The app runs in two containers built from the source on your machine: `utuberest` (the API with `yt-dlp` and `ffmpeg`) and `utubefront` (the page, and the proxy to the API).

The app has **no sign-in** yet (`AUTH_MODE=none`, the default and only mode today) and uses your YouTube cookies. Keep it on your own network or behind a VPN; do not expose it to the internet.

Commands work in PowerShell (Windows) and in a Linux shell unless said otherwise. Run them in the repository folder.

## 1. Requirements

- **Linux:** Docker Engine with the Compose and Buildx plugins, and git. Your user must be able to run `docker` (member of the `docker` group), or put `sudo` before the commands.
- **Windows:** Docker Desktop (running, Linux containers) and git.
- Internet access for the build.

## 2. Get the code

```powershell
git clone https://github.com/sebastiankozub/UDownload.git
```

```powershell
cd UDownload
```

## 3. Settings

Optional: `.env` comes with the code and holds the defaults.

Every setting is explained in `.env` itself. To change one, remove the `#` before it and edit the value. `.env` is tracked by git: if an update changes it too, see [Update](#update).

Common changes:

- **Port:** `FRONT_PORT=8080` (HTTP), `HTTPS_PORT=8443` (HTTPS).
- **Download folder:** `DOWNLOADS_DIR=/mnt/media/youtube`, on Windows `DOWNLOADS_DIR=D:/media/youtube`. Files already downloaded are not moved.
- **Owner of the files (Linux):** set `PUID` and `PGID` to what `id -u` and `id -g` print. New downloads belong to you and you can replace the cookies file without `sudo`. Files downloaded before the change keep their owner: `sudo chown -R "$(id -u):$(id -g)" download`.
- **Other devices over HTTPS:** `CERT_HOSTS=192.168.1.10,nas.local` (your server's address and name), before the first start.

- **Passwords:** put `ADMIN_EMAIL` and `ADMIN_PASSWORD` (`AUTH_MODE=local`) in a new file `.env.local` next to `.env`. Git ignores it, and its lines win over `.env` (development: `.env.dev.local`). Any API setting can go there, but not `AUTH_MODE`, which stays in `.env`.

After editing `.env` or `.env.local` later, apply it with `docker compose up -d`.

## 4. YouTube cookies

Optional, but YouTube often refuses requests without them. Export them as described in [COOKIES_SETUP.md](COOKIES_SETUP.md) and save the file as `cookies/youtube.txt` (or `youtube.txt` in your `COOKIES_DIR`). It can be added or replaced while the app runs.

## 5. Start

```powershell
docker compose up -d --build
```

The first build takes several minutes. The containers start again after a reboot. No Compose? See [Without Compose](#without-compose).

## 6. Check

- Open `http://<server>:64200` or `https://<server>:64243` (`<server>` is `localhost` on the same machine).
- HTTPS uses a self-signed certificate made on first start, so the browser warns. To use your own, put `server.crt` and `server.key` in `config/tls/` and run `docker compose restart utubefront`.
- Open `http://<server>:64200/api/Values`: an answer means the API, `yt-dlp` and `ffmpeg` work.
- Search for something.

With `BASE_PATH=/udownload` the addresses are `http://<server>:64200/udownload/`.

## Day to day

| To | Run |
|---|---|
| see the API log | `docker compose logs -f utuberest` |
| see the proxy log | `docker compose logs -f utubefront` |
| stop and remove the containers (files stay) | `docker compose down` |
| start, or apply changes in `.env` | `docker compose up -d` |
| apply changes in `config/appsettings.json` | `docker compose restart utuberest` |

## Update

Gets the new app and the newest `yt-dlp`:

```powershell
git pull
```

```powershell
docker compose up -d --build
```

Downloads, cookies and config are kept, and so are your changes in `.env`. If `git pull` stops because `.env` changed in the update, run `git stash`, `git pull`, `git stash pop`, and resolve a conflict if git reports one.

An install made before `.env` was part of the code has its own untracked `.env`, and the first `git pull` refuses to overwrite it. Rename it (`mv .env .env.mine`), pull, then copy your settings into the new `.env`.

Check the `yt-dlp` version:

```powershell
docker compose exec utuberest yt-dlp --version
```

## Back up

Copy `.env` and the folders `config`, `cookies` and `download` (or the folders you set in `.env`). `data` holds only a cache. The cookies file gives access to your YouTube account: store the copy accordingly.

## Troubleshooting

Start with the log: `docker compose logs --tail 100 utuberest`.

| You see | Fix |
|---|---|
| "YouTube asks to sign in" (log: "Sign in to confirm you're not a bot") | The cookies are missing or expired. [Export them again](COOKIES_SETUP.md) and replace `youtube.txt`. No restart needed. |
| "yt-dlp is out of date", searches find nothing, no formats (log: "n challenge solving failed", "Signature solving failed", "Only images are available") | [Update](#update). This rebuilds the image with the newest `yt-dlp`. |
| The page shows errors, log: "Auth mode 'local' is not available yet" or "Unknown auth mode" | Set `AUTH_MODE=none` (or comment the line out) in `.env`, then `docker compose up -d`. |
| "port is already allocated" on start | Change `FRONT_PORT` or `HTTPS_PORT` in `.env`. |
| "Permission denied" in the log (Linux) | Set `PUID` and `PGID`, then `docker compose up -d`. For old downloads see the `chown` command in [Settings](#3-settings). |
| The page does not open from another device | Allow the two ports in the server's firewall. |

## Development setup

Starts the API in Development mode with Swagger at `https://localhost:7101/swagger`, reachable from this computer only. It needs the ASP.NET development certificate ([reference.md](reference.md#running-details)) and works on Windows. It reads `.env.dev` and ignores `.env`.

```powershell
docker compose --env-file .env.dev up --build utuberest
```

Ctrl+C stops it. To remove the containers:

```powershell
docker compose --env-file .env.dev down
```

Development and production use the same containers, so starting one replaces the other. The frontend dev server and tests are described in the [README](../README.md#for-development).

## Without Compose

The same two setups with plain `docker` (23 or newer, with Buildx). `.env.local` is read only by compose: with plain `docker`, add `--env-file .env.local` after `--env-file .env` when you have one. `docker` does not read `.env` for ports, folders or the user, so change those in the commands: ports are the left side of `-p`, folders the left side of `-v`, and the user is `1654:1654` (on Linux use your `id -u`:`id -g` in both places).

### Build and prepare (both setups)

```powershell
docker build -t utuberest -f UtubeRest/Dockerfile .
```

```powershell
docker build -t utubefront UtubeFront
```

```powershell
docker network create udownload
```

Create the folders and give them to the user:

```powershell
docker run --rm -v "${PWD}/download:/mnt/downloads" -v "${PWD}/cookies:/mnt/cookies" -v "${PWD}/config:/mnt/config" -v "${PWD}/data:/mnt/data" alpine:3 sh -c "mkdir -p /mnt/data/cache /mnt/config/tls && chown 1654:1654 /mnt/downloads /mnt/data && chown -R 1654:1654 /mnt/cookies /mnt/config /mnt/data/cache"
```

### Production

Needs a `.env` file ([step 3](#3-settings)), which passes the `YtDlp__*` settings to the API.

```powershell
docker run -d --name utuberest --network udownload --restart unless-stopped --user 1654:1654 --env-file .env -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" utuberest
```

The API container must be named `utuberest`: the proxy looks for that name. For a base path or certificate names add `-e BASE_PATH=/udownload` or `-e CERT_HOSTS=192.168.1.10` to the next command.

```powershell
docker run -d --name utubefront --network udownload --restart unless-stopped -p 64200:80 -p 64243:443 -v "${PWD}/config/tls:/etc/udownload/tls" utubefront
```

Logs: `docker logs -f utuberest`. To update: `git pull`, build again, remove the containers and run them again.

### Development

PowerShell on Windows. Remove the production containers first.

```powershell
docker run --rm -it --name utuberest --network udownload --user 1654:1654 --env-file .env.dev -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -e ASPNETCORE_ENVIRONMENT=Development -e ASPNETCORE_HTTP_PORTS=8080 -e ASPNETCORE_HTTPS_PORTS=8081 -p 127.0.0.1:5101:8080 -p 127.0.0.1:7101:8081 -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" -v "${env:APPDATA}/Microsoft/UserSecrets:/home/app/.microsoft/usersecrets:ro" -v "${env:APPDATA}/ASP.NET/Https:/home/app/.aspnet/https:ro" utuberest
```

Ctrl+C stops and removes it.

### Stop and remove

```powershell
docker rm -f utubefront utuberest
```

```powershell
docker network rm udownload
```

Images, if you no longer need them: `docker rmi utubefront utuberest`. Your files stay.
