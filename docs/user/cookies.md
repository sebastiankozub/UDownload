# YouTube cookies

`yt-dlp` uses your YouTube cookies when the file `cookies/youtube.txt` exists (the folder is `COOKIES_DIR` in `.env`). The file must be in the Netscape `cookies.txt` format, which the extensions below write.

## Export

YouTube changes the session cookies while you keep using a session, so cookies exported from your everyday browser window stop working within about 30 minutes. Export from a session you never use again:

1. Install an export extension and allow it in private windows: "Get cookies.txt LOCALLY" (Chrome, Edge) or "cookies.txt" (Firefox).
2. Open a **new private window** and sign in to YouTube there.
3. In the same tab, open `https://www.youtube.com/robots.txt`.
4. Export the cookies of `youtube.com` with the extension.
5. **Close the private window.**

## Put the file in place

Save it as `youtube.txt` in the `cookies` folder of the app. On a server, copy it there, for example:

```powershell
scp youtube.txt user@server:UDownload/cookies/youtube.txt
```

No restart is needed. `yt-dlp` writes refreshed cookies back to the file, so it must stay writable by the app. On Linux, set `PUID` and `PGID` ([settings](settings.md#folders-and-their-owner)) to replace it without `sudo`.

When a search says "YouTube asks to sign in", export again.

The file gives access to your account: never commit it or share it. To stop using cookies, set `YtDlp__UseCookies=false` in `.env`.
