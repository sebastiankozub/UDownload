# CLAUDE.md

Project context, endpoints, paths and conventions live in the shared instructions file (also used by GitHub Copilot):

@.github/copilot-instructions.md

Update that file, not this one, when the project state changes. This file only holds Claude Code specifics.

## Build and run

The backend only works inside its Linux container (it calls `yt-dlp`/`ffmpeg` and uses `/home/app/...` paths), so run it with Docker, not `dotnet run`.

```powershell
# backend in Docker: https://localhost:7101/swagger, http://localhost:5101
docker compose up --build

# frontend: http://localhost:64100
cd UtubeFront; npm install; npm start
```

- HTTPS in the container uses the Visual Studio dev certificate (`%APPDATA%\ASP.NET\Https\UtubeRest.pfx` plus its password in user secrets), mounted by `docker-compose.override.yml`. If it's missing: `dotnet dev-certs https -ep "$env:APPDATA\ASP.NET\Https\UtubeRest.pfx" -p <password>` and `dotnet user-secrets set "Kestrel:Certificates:Development:Password" <password> --project UtubeRest`.
- Visual Studio alternatives: the `Docker Compose` launch profile, or the `Container (Dockerfile)` profile of `UtubeRest` (same ports 7101/5101, same volumes).
- Smoke test once it runs: `GET https://localhost:7101/api/Values` (checks `ffmpeg` and `yt-dlp` in the container).

## Checking changes

- Backend compiles: `dotnet build UtubeRest/UtubeRest.csproj` (works on Windows; running doesn't).
- Frontend compiles: `cd UtubeFront; npx ng build --configuration development`.
- Backend tests: `dotnet test UtubeRest.Tests` (xUnit, runs on Windows, no container needed). They use saved `yt-dlp` output from `UtubeRest.Tests/Fixtures/`, never live YouTube calls. Use this path, not a bare `dotnet test`: the solution also holds the Function App projects and `docker-compose.dcproj`.
- Frontend has Karma specs (`npm test`), mostly scaffold.
- `UtubeRest/UtubeRest.http` has sample requests.

## Working rules

- Don't commit anything from `download/` or `cookies/` (media and personal cookies).
- Don't touch `UtubeFunctionApp` / `NewFunctionAppCsproj` unless asked.
- Don't run `yt-dlp` against YouTube on the host to "test" changes: it runs in the container, with the user's cookies.
- Commit messages: Conventional Commits, see "Commit messages" in the shared instructions.
