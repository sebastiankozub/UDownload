# Settings

## Where settings live

| File | Holds | Tracked by git |
|---|---|---|
| `.env` | ports, folders, sign-in mode, folder owner, `yt-dlp` options. Every line is commented out and explained; remove the `#` and edit the value to change one | yes |
| `.env.local` | your secrets (`ADMIN_EMAIL`, `ADMIN_PASSWORD`) and any API setting; its lines win over `.env`. Create it next to `.env` | no |
| `config/appsettings.json` | API settings without a line in `.env`; written on first start with every setting commented out, never overwritten | no |

Order for API settings: `.env.local`, then `.env`, then `config/appsettings.json`, then the built-in defaults. `AUTH_MODE`, ports, folders and `PUID`/`PGID` are read by Compose from `.env` only.

Apply changes:

- `.env` or `.env.local`: `docker compose up -d`
- `config/appsettings.json`: `docker compose restart api`

`.env` is part of the code, so an update may change it too: see [update](update.md#if-git-pull-stops).

## Common changes

### Ports

`FRONT_PORT=8080` (HTTP, default 64200), `HTTPS_PORT=8443` (HTTPS, default 64243). `80` and `443` drop the port from the address.

### A second install on the same machine

Every clone is the Compose project `reelnest`, whatever its folder is called, so `docker compose up -d` in a second clone would replace the first one's containers. Give the second clone its own name and ports in its `.env`: `COMPOSE_PROJECT_NAME=reelnest-test`, plus `FRONT_PORT` and `HTTPS_PORT` that are free.

### Address under a path

`BASE_PATH=/reelnest` serves the app at `http://<server>:64200/reelnest/`, e.g. behind another reverse proxy.

### HTTPS certificate

On first start the app makes a self-signed certificate in `config/tls/` for `localhost`, `127.0.0.1` and the names in `CERT_HOSTS` (comma separated, e.g. `CERT_HOSTS=192.168.1.10,nas.local`). After changing `CERT_HOSTS`, delete `config/tls/server.crt` and `server.key` and run `docker compose up -d`.

Your own certificate: put `server.crt` and `server.key` in `config/tls/`, then `docker compose restart web`.

### Folders and their owner

| Setting | Default | Holds |
|---|---|---|
| `DOWNLOADS_DIR` | `./download` | the downloaded media |
| `COOKIES_DIR` | `./cookies` | `youtube.txt`, your YouTube cookies |
| `CONFIG_DIR` | `./config` | `appsettings.json`, `tls/` |
| `DATA_DIR` | `./data` | the database `reelnest.db` (users, profiles; `udownload.db` before the rename, moved on start) and the `yt-dlp` cache |

On Windows write paths with forward slashes: `DOWNLOADS_DIR=D:/media/youtube`. Files already downloaded are not moved when you change a folder: move them yourself while the app is stopped.

**Linux:** set `PUID` and `PGID` to what `id -u` and `id -g` print. New files then belong to you and you can replace the cookies file without `sudo`. Files made before the change keep their owner: `sudo chown -R "$(id -u):$(id -g)" download`.

### Sign-in

| `AUTH_MODE` | Who uses the app |
|---|---|
| `none` (default) | no sign-in: everyone who reaches the app is the Owner, an admin |
| `local` | accounts with e-mail and password, on the app's sign-in page |
| `oidc` | not available yet: the API stops with a message |

For `local`, put the owner's e-mail and password (at least 8 characters) in `.env.local`:

```
ADMIN_EMAIL=you@example.com
ADMIN_PASSWORD=a-long-password
```

They are read at every start: changing them and running `docker compose up -d` changes the owner's sign-in, which is also the way back from a forgotten owner password. Profiles made in `none` mode stay the owner's.

`LOCAL_SIGNUP` says whether people can create their own account on the sign-in page: `approval` (default: the new account waits until an admin approves it on the Users page), `open` (usable at once; trusted networks only) or `off` (only admins add users). No e-mail is ever sent.

### Default theme

`DEFAULT_THEME=green` makes Green the colour theme for browsers that have not picked one (any theme's name, case ignored). Once an admin sets the default on the Themes page, that choice wins. A name that matches no enabled theme gives Azure and a warning in the log.

### yt-dlp

`YtDlp__*` lines in `.env`, all explained there. The ones most often changed:

- `YtDlp__RateLimit=2M`: download speed limit per second.
- `YtDlp__DownloadTimeoutSeconds`: raise it when large downloads at a low rate limit time out (default 7200, two hours).
- `YtDlp__UseCookies=false`: stop using the cookies file.
