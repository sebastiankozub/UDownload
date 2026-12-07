# yt-dlp commands and notes

Tried-out `yt-dlp` commands for this project, plus what is known about search, filtering and sorting.
Merged from the former `yt-dlp-interesting-commands.txt` and `yt-dlp-search-summary.md`.

References in the repository root: `yt-dlp-help.txt` (`yt-dlp --help` output) and `yt-dlp-README.md` (copy of the upstream README, large: search it, don't read it whole).

## Running the commands

Run them **inside the backend container**, where `yt-dlp`, `ffmpeg`, Node.js, the cookies and the download volume are:

```powershell
docker exec -it UtubeRest bash
```

The container name depends on how it was started (`UtubeRest` from the Visual Studio container profile, `*-utuberest-1` from Docker Compose; see `docker ps`).

Almost every command needs the same prefix. In the examples below it is written as `$YT`:

```bash
YT='yt-dlp --js-runtimes node --cookies /home/app/cookies/youtube.txt'
```

- `--js-runtimes node`: YouTube requires solving a JS challenge; without a JS runtime downloads fail or are limited to low quality. The app writes `--js-runtime node` (works as an unambiguous abbreviation of `--js-runtimes`).
- `--cookies`: the browser-exported cookies file (see `COOKIES_SETUP.md`).
- Add `-vU` when debugging: verbose output and an update check.

## Metadata without downloading

- `--dump-json` (`-j`) prints JSON metadata and **does not download** (it implies `--simulate`).
- `--print-json` **does download** unless `--simulate` is added. The accidental downloads in this repo came from `--print-json`; use `--dump-json`.
- `--print TEMPLATE` prints selected fields (also without downloading), e.g. `--print '%(id)s\t%(title)s'`.
- `--flat-playlist` gives faster, lighter search results when only summary fields are needed.

The app uses `--dump-json` for search and for the format manifest (`YtService`).

## Formats of a video

```bash
$YT --list-formats wG0kHWoh3Ms
$YT --list-formats "https://www.youtube.com/watch?v=e4Pto7KN604"
$YT --dump-json jpFMVzCmMTw          # full manifest as JSON, as used by /api/Search/fetchmanifest
```

Sample manifests are saved in `jsons/`.

## Download

```bash
# best video + best audio, merged by ffmpeg
$YT -f bv+ba -o '/home/app/downloads/%(title)s.%(id)s.video.%(ext)s' TRx2PHROHpc

# single pre-merged "best" format
$YT -f best -o '/home/app/downloads/%(title)s.%(id)s.audio.%(ext)s' wG0kHWoh3Ms

# chosen format ids (from --list-formats): video 137 + audio 140
$YT -f 137+140 -o '/home/app/downloads/%(title)s.[%(id)s].%(ext)s' TRx2PHROHpc
```

`-S` / `--format-sort` sorts **media formats** of one video (choosing what to download), not search results.

## Search

### Plain search: `ytsearchN:`

```bash
$YT --dump-json "ytsearch20:sha la la la"
$YT --print title "ytsearch4:youtube-dl"
$YT --print '%(id)s\t%(title)s' "ytsearch4:van damme"
```

This is what `/api/Search` does (`ytsearch{count}:{query}` with `--dump-json`).

### Newest first: `ytsearchdateN:`

```bash
$YT --dateafter now-3years --print '%(upload_date)s\t%(id)s\t%(title)s' "ytsearchdate50:van damme"
$YT --dateafter now-10years --print '%(upload_date)s\t%(id)s\t%(title)s' "ytsearchdate100:rammstein concert"
```

Oldest first: add `--playlist-reverse`:

```bash
$YT --dateafter now-3years --playlist-reverse --print '%(upload_date)s\t%(id)s\t%(title)s' "ytsearchdate100:van damme"
```

`ytsearchdate` works in the commands above but isn't documented in the bundled `yt-dlp-help.txt` / `yt-dlp-README.md`. Treat it as possibly unstable.

### Title phrase: `intitle:"..."`

YouTube query syntax passed through inside the search string:

```bash
$YT --dateafter now-20years --print '%(upload_date)s\t%(id)s\t%(title)s' "ytsearchdate1000:intitle:\"rammstein concert\""
```

### YouTube search URLs

A search URL copied from the browser carries YouTube's own sort/filter state (the `sp=` parameter), and is the best-documented path (`youtube:search_url`):

```bash
$YT --dump-json "https://www.youtube.com/results?search_query=rammstein+concert"
$YT --dump-json "https://www.youtube.com/results?search_query=python&sp=EgIQAg%253D%253D"
$YT --dump-json "https://www.youtube.com/@AsapSCIENCE/search?query=relativity"
```

More sample URLs:

- `https://www.youtube.com/results?baz=bar&search_query=youtube-dl+test+video&filters=video&lclk=video`
- `https://www.youtube.com/results?q=test&sp=EgQIBBgB`

## Filtering

### By date

```bash
--date 20240101
--dateafter now-3years
--datebefore today-2weeks
```

Formats: `YYYYMMDD`, or relative like `now-3years`, `today-14days`, `yesterday-2weeks`.

### By any field: `--match-filters`

```bash
--match-filters "duration >= 1800"
--match-filters "view_count >=? 100000"
--match-filters "like_count >=? 5000"
--match-filters "average_rating >=? 4.5"
--match-filters "title ~= '(?i)\brammstein concert\b'"
--match-filters "description ~= '(?i)live'"
--match-filters "!is_live"
```

- `~=` is a regex match; `(?i)` makes it case-insensitive.
- `>=?` also passes when the field is missing.
- Conditions in one filter are combined with `&` (AND); several `--match-filters` options are OR-ed.
- The older name `--match-filter` (singular) also works.

### Stopping early and slicing

```bash
--break-match-filters "upload_date < 20240101"   # stop at the first entry that doesn't match
--break-on-existing
--max-downloads 100
-I 1:20                                          # --playlist-items: only entries 1-20
-I ::-1                                          # reversed
--playlist-end 100
```

`--lazy-playlist` processes entries as they arrive but disables `--playlist-reverse`.

### Size

`--min-filesize` / `--max-filesize` exist but guard downloads; they are not useful for ranking search results, and size metadata is often missing.

## Recipes

```bash
# long videos (20 min+) from the last 10 years
$YT --dump-json --dateafter now-10years --match-filters "duration >= 1200" "ytsearch200:rammstein concert"

# long concerts, newest first, with duration in the output
$YT --dateafter now-20years --match-filters "duration >= 1800" \
  --print '%(upload_date)s\t%(duration_string)s\t%(id)s\t%(title)s' \
  "ytsearchdate8000:intitle:\"rammstein concert\""

# title regex combined with duration
$YT --dump-json --match-filters "duration >= 1200 & title ~= '(?i)concert'" "ytsearch100:rammstein"

# popular, well-rated
$YT --dump-json --match-filters "average_rating >=? 4.5 & like_count >=? 5000" "ytsearch50:live performance"

# one line per result including the description, newlines flattened
$YT --dateafter now-30years --match-filters "duration >= 1200" \
  --print '%(upload_date)s\t%(duration_string)s\t%(id)s\t%(title)s\t%(description)s' \
  --parse-metadata "description:(?s)(?P<description>.+)" \
  --replace-in-metadata "description" "[\n\r]+" " " \
  "ytsearchdate1000:intitle:\"concert rammstein\""
```

## What yt-dlp can't do here

- **Sort search results by rating, views or size**: there is no switch for that. Filter with `--match-filters`, then sort in the app after collecting the JSON.
- **Exact date sort guarantees**: `ytsearchdate` is undocumented; for reliable sort/filter state use a YouTube search URL with `sp=`.

See [IDEAS.md](IDEAS.md) for how these could become advanced search in the app.
