# Development

Backend in a container, frontend from the Angular dev server with live reload. How the app is installed for real: [user guide](../user/README.md).

## Requirements

- Docker Desktop (Windows) or Docker Engine with Compose and Buildx.
- .NET 8 SDK (build, tests, migrations), Node.js 20+ (frontend).
- The ASP.NET dev certificate for the API's HTTPS port. Visual Studio makes it; otherwise:
  ```powershell
  dotnet dev-certs https -ep "$env:APPDATA\ASP.NET\Https\ReelNest.Api.pfx" -p <password>
  ```
  ```powershell
  dotnet user-secrets set "Kestrel:Certificates:Development:Password" <password> --project ReelNest.Api
  ```

Never run the backend with `dotnet run`: `yt-dlp`, `ffmpeg` and Node.js live only in the container.

## Run

1. Backend (also runs the one-shot `init` service that prepares the folders):
   ```powershell
   docker compose --env-file .env.dev up --build api
   ```
   Swagger: `https://localhost:7101/swagger`, API also on `http://localhost:5101`, both bound to this computer only. Ctrl+C stops it; `docker compose --env-file .env.dev down` removes it. Use `--build` after every backend change: the container runs the built image, not your source.
2. Frontend, in a second terminal:
   ```powershell
   cd ReelNest.Web; npm install; npm start
   ```
   UI: `http://localhost:64100`, reloads on every change. Its API address is `/api` (`public/config.json`), which `ng serve` forwards to `http://localhost:5101` (`proxy.conf.json`), so page and API share an origin and cookies work in private windows too. Moved the API port in `.env.dev`? Change the proxy target. Restart `npm start` after adding packages or changing `angular.json`.

`.env.dev` (committed, no secrets) picks both compose files and the dev ports; `.env` is not read. Secrets for development (`ADMIN_EMAIL`, `ADMIN_PASSWORD` with `AUTH_MODE=local`) go in `.env.dev.local`, which git ignores.

Development and production share container names, ports and `data\reelnest.db`: run one at a time (`docker ps` first; `--force-recreate` after a failed `up`).

Smoke test: `GET https://localhost:7101/api/Account/me`.

## Check

```powershell
dotnet test ReelNest.Api.Tests
```

```powershell
cd ReelNest.Web; npm test
```

```powershell
docker compose -f docker-compose.yml build
```

The last one proves the production images still build, which Visual Studio's Docker mode never does.

Clicking through the real app: [manual checks](manual-checks.md) lists the checks still waiting and how to run each mode (development or production, `none` or `local`) with the commands per check.

Builds alone: `dotnet build ReelNest.Api/ReelNest.Api.csproj`, `cd ReelNest.Web; npx ng build --configuration development`.

## Database migrations

After `dotnet tool restore`:

```powershell
dotnet ef migrations add <Name> --project ReelNest.Api/ReelNest.Api.csproj --startup-project ReelNest.Api/ReelNest.Api.csproj --context <Module>DbContext --output-dir Modules/<Module>/Migrations --namespace ReelNest.Api.<Module>.Migrations
```

Without `--startup-project` it picks the `.dcproj`. For a module's first migration the model snapshot lands in `ReelNest.Api/ReelNest.Api/<Module>/Migrations/`: move it next to the migration. Migrations run on API start and cannot be rolled back by the app: users downgrade by restoring a backup ([update](../user/update.md#downgrade)), so a migration that drops or renames data deserves a line in the commit message.

## Visual Studio

Open `ReelNest.sln`. Two launch profiles run the API in a container:

- **Docker Compose** (the `docker-compose` project): the same compose files as above; reads `.env`, not `.env.dev`.
- **Container (Dockerfile)** (`ReelNest.Api` project): its own mounts of `cookies`, `download` and `data` at `/home/app/...` (`ReelNest.Api/Properties/launchSettings.json`), ignores `.env`, runs in `none` auth mode, ports 7101/5101.

Both run the DLL built on the host inside `reelnest-api:dev`, not the Dockerfile's build stages: after changes to project files, files the image copies or the Dockerfile, also run `docker compose -f docker-compose.yml build`.

Mount problems: check Docker Desktop shares the drive (Settings > Resources > File sharing) and look at `docker inspect` on the API container (`docker ps` shows its name) for the mounts.

## Without Compose (development)

PowerShell on Windows, after the build and prepare steps of [without Compose](../user/without-compose.md); remove the production containers first. Ctrl+C stops and removes it.

```powershell
docker run --rm -it --name reelnest-api --network reelnest --network-alias reelnest-api --user 1654:1654 --env-file .env.dev -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -e ASPNETCORE_ENVIRONMENT=Development -e ASPNETCORE_HTTP_PORTS=8080 -e ASPNETCORE_HTTPS_PORTS=8081 -p 127.0.0.1:5101:8080 -p 127.0.0.1:7101:8081 -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" -v "${env:APPDATA}/Microsoft/UserSecrets:/home/app/.microsoft/usersecrets:ro" -v "${env:APPDATA}/ASP.NET/Https:/home/app/.aspnet/https:ro" reelnest-api
```
