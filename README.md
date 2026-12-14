# ReelNest

A self-hosted YouTube helper for a **homelab**: search YouTube, pick the audio/video formats you want, download them with [`yt-dlp`](https://github.com/yt-dlp/yt-dlp) onto a local disk, then browse and play them from your own server in the browser.

> **Experimental and educational use only.** Respect YouTube's terms and copyright. Keep it on your LAN or behind a VPN; don't expose it to the internet.

One Docker host on your network (mini PC, NAS, home server) runs two containers: the API (ASP.NET Core 8 with `yt-dlp`, `ffmpeg` and Node.js) and the web page (Angular 19 behind nginx). Every device in the house uses it through a browser.

**What it does:** video, playlist and channel search without ads or recommendations, with sorting and filters; paste any YouTube link; pick formats and download (merged with `ffmpeg`); list, play, delete downloaded files; profiles; optional sign-in with family accounts.

**Not yet:** download progress, a publicly trusted certificate, single sign-on.

## Quick start

Needs Docker (with Compose) and git.

```powershell
git clone https://github.com/sebastiankozub/ReelNest.git
```

```powershell
cd ReelNest
```

```powershell
docker compose up -d --build
```

Open `http://<server>:64200` (or `https://<server>:64243`, self-signed certificate). YouTube usually wants your [cookies](docs/user/cookies.md).

## Documentation

- **Users:** [user guide](docs/user/README.md): [install](docs/user/install.md), [settings](docs/user/settings.md), [using the app](docs/user/using.md), [update, downgrade, back up](docs/user/update.md), [troubleshooting](docs/user/troubleshooting.md).
- **Developers:** [development](docs/dev/development.md), [developer docs](docs/dev/README.md) (endpoints and screens, known gaps, ideas, `yt-dlp` notes), roadmap in [.dev-flow/roadmap.md](.dev-flow/roadmap.md).
- **AI agents:** [CLAUDE.md](CLAUDE.md).

| Folder | What |
|---|---|
| `ReelNest.Api` | ASP.NET Core 8 API, wraps `yt-dlp` / `ffmpeg`; runs only in its Linux container |
| `ReelNest.Api.Tests` | xUnit tests of the API, on saved `yt-dlp` output |
| `ReelNest.Web` | Angular 19 web UI (Angular Material), served by nginx, which also proxies the API |
| `.dev-flow` | roadmap, domain, decisions, slices |
