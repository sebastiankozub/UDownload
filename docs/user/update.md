# Update, downgrade, back up

## Before any update or downgrade

1. **Back up** (below), at least the `data` folder. The database `data/reelnest.db` (`data/udownload.db` before the rename) holds users and profiles, and every new version may change its structure on its first start. That change cannot be undone by an older version.
2. See what is coming:
   ```powershell
   git fetch
   ```
   ```powershell
   git log --oneline HEAD..origin/master
   ```
   Look for `.env`, sign-in (`AUTH_MODE`, `LOCAL_SIGNUP`) and folder changes. New settings appear in `.env`, commented out with their default.

## Update

Gets the new app and the newest `yt-dlp`:

```powershell
git pull
```

```powershell
docker compose up -d --build
```

Then check the log for errors (`docker compose logs --tail 100 api`) and search for something. Downloads, cookies, config, the database and your `.env` changes are kept.

### From UDownload to ReelNest

The app was renamed to ReelNest. This one update needs a different order, because the containers get new names (`reelnest-api-1`, `reelnest-web-1` instead of `<folder>-utuberest-1`, `<folder>-utubefront-1`):

1. Stop the old app **before** pulling: `docker compose down`.
2. `git pull`, then `docker compose up -d --build`.

**More than one clone on this machine** (e.g. a test install): every clone is now the Compose project `reelnest`, whatever its folder is called, so starting the second one would replace the first one's containers. Before `up` in each extra clone, give it its own name and free ports in its `.env` (`COMPOSE_PROJECT_NAME=reelnest-test`, `FRONT_PORT`, `HTTPS_PORT`; see [settings](settings.md)).

What changes:

- **Kept:** downloads, cookies, config, `.env`, users, profiles, each browser's profile and theme. On the first start the API moves `data/udownload.db` to `data/reelnest.db`; the log says so.
- **Sign in again** (`local` mode only): every browser asks for the password once.
- **Commands** name the services `api` and `web`: `docker compose logs api` instead of `... utuberest`.
- **The repository** is now `https://github.com/sebastiankozub/ReelNest`. GitHub sends the old address there, so `git pull` keeps working; to use the new one: `git remote set-url origin https://github.com/sebastiankozub/ReelNest.git`. Your folder keeps its name.
- **The old images** can go: `docker rmi utuberest utubefront`.

Pulled first? The old containers still run and hold the ports, so `up` fails. Stop them by their old project name (the folder's name in lower case, usually `udownload`), then start again (`--remove-orphans`: the old services are not in the new compose file, so only that flag removes them):

```powershell
docker compose -p udownload down --remove-orphans
```

```powershell
docker compose up -d --build
```

Update when searches suddenly find nothing or formats are missing: YouTube changes often and only a new `yt-dlp` follows it. `docker compose up -d --build` installs a newer `yt-dlp` whenever one has been released, even when `git pull` brought no new app code.

### If git pull stops

`.env` is part of the code. If you changed it and the update changes it too, `git pull` stops. Keep your changes and take the new file:

```powershell
git stash
```

```powershell
git pull
```

```powershell
git stash pop
```

If git reports a conflict in `.env`, open it, keep your values and the new lines, and remove the conflict markers. Secrets belong in `.env.local`, which git never touches.

An install made before `.env` was part of the code has its own untracked `.env`, and the first `git pull` refuses to overwrite it. Rename it (`mv .env .env.mine`), pull, then copy your settings into the new `.env`.

## Downgrade

Go back to an older version only with the backup made before the update:

1. Stop the app: `docker compose down`.
2. Pick the version: `git log --oneline`, then `git checkout <commit>`.
3. Restore the `data` folder from the backup made **before** the update. An older version cannot read a database a newer one has changed; users, profiles and accounts created since that backup are lost. Back to a version from before ReelNest: also delete `data/reelnest.db` (with any `reelnest.db-*` files), or the next update keeps that one and ignores the restored `udownload.db`.
4. `docker compose up -d --build`.

What a downgrade does not undo:

- **`yt-dlp`**: every build installs the newest one, whatever the app version. An old app with a new `yt-dlp` usually works; an old `yt-dlp` cannot be chosen.
- **`config/appsettings.json`** and **`.env`**: settings the older version does not know are ignored; a value it does not know (e.g. an `AUTH_MODE` it lacks) can stop the API with a message.
- **Files** downloaded by the newer version stay in the download folder.

Back to the newest version: `git checkout master`, `git pull`, `docker compose up -d --build`.

## Back up

Stop the app first (`docker compose down`) so the database is not written while you copy, then copy:

- `.env` and `.env.local`,
- the folders `config`, `cookies`, `data` and `download` (or the folders you set in `.env`).

`download` is the large one: back it up as you would any media library. The cookies file gives access to your YouTube account: store the copy accordingly.

**Restore:** stop the app, put the files back, `docker compose up -d`. On Linux keep the owner (`PUID`/`PGID`), or run the `chown` command from [settings](settings.md#folders-and-their-owner).
