# 001: separate search pages for videos, playlists and channels

Status: accepted
Date: 2026-12-07

## Problem

`/search` finds only videos: `SearchResultParser.Parse` drops every playlist and channel, and `SourceFilter` always asks for videos. Playlists and channels have different fields and different filters, and opening one should not lose the result list.

## Options

| Option | For | Against |
|---|---|---|
| A. One page with a type switch | one component | columns and filters change with the type; opening an item replaces the list |
| B. A page per type, opened item shown on the right | each page shows only what applies; the list stays | three pages, shared parts to extract |
| Do nothing | | no playlists or channels |

## Decision

B (chosen by the user).

- `/video-search`: today's `/search`, renamed.
- `/playlist-search` and `/channel-search`: result list on the left; clicking an item streams its videos into a panel on the right.
- The browser sends an id, never a URL; the backend builds the YouTube URL (`/playlist?list=<id>`, `/channel/<id>/videos`).

## Not doing

- Paging.
- Pasting a URL (S10) and bookmarkable searches (S11): later slices.

## Risks and how we check them

| Risk | Experiment or test | Result |
|---|---|---|
| Playlist and channel search return too little to show | flat search with `sp=EgIQAw%3D%3D` / `EgIQAg%3D%3D` in the container, 2026-12-07 | channels: name, followers, verified, avatar, description. Playlists: title, link, thumbnails; no video count seen |
| Opening an item does not list videos | playlist URL and `/@name/videos` in the container | both list videos; a bare channel URL mixes videos, live and Shorts. `/channel/<id>/videos` not tried yet |
| A huge channel or playlist floods the panel | count field as on the video page, `--playlist-end` | `--playlist-end` verified on playlist and channel URLs |

## Slices

1. `video-search-page`: rename route, component and menu; extract the video table so the panel can reuse it.
2. `keep-results`: results survive page changes. Moved ahead of the panels (2026-12-07): it turns the video list into a plain class held by a search session service, which the panels then reuse.
3. `playlist-search`: playlist results, panel with the playlist's videos (S7).
4. `channel-search`: channel results, panel with the channel's videos (S7).
5. `search-in-channel`: search box in the channel panel (S8).

## Answers

1. Clicking a video in the panel opens its format picker, as on the video page.
2. The panel's video count is set like on the video page (field, default 20, at most 10000), applied with `--playlist-end`.
3. The playlist and channel pages filter by phrase, count and title only.
4. Results are kept when switching pages or coming back from the format picker, as its own slice (`keep-results`).
5. `/search` redirects to `/video-search`.
