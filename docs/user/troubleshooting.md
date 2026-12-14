# Troubleshooting

Start with the log:

```powershell
docker compose logs --tail 100 utuberest
```

| You see | Fix |
|---|---|
| "YouTube asks to sign in" (log: "Sign in to confirm you're not a bot") | The cookies are missing or expired. [Export them again](cookies.md) and replace `youtube.txt`. No restart needed. |
| "yt-dlp is out of date", searches find nothing, no formats (log: "n challenge solving failed", "Signature solving failed", "Only images are available") | [Update](update.md#update): the rebuild installs the newest `yt-dlp`. |
| The API stops at start naming `AUTH_MODE`, "Unknown auth mode" or `oidc` | Set `AUTH_MODE` to `none` or `local` in `.env`, then `docker compose up -d`. |
| The API stops at start naming `ADMIN_EMAIL`, `ADMIN_PASSWORD` or `LOCAL_SIGNUP` (`local` mode) | Set them in `.env.local` ([settings](settings.md#sign-in)); the password needs at least 8 characters, `LOCAL_SIGNUP` is `off`, `approval` or `open`. "belongs to another user": `ADMIN_EMAIL` is the e-mail of an account someone else has; set the owner's own e-mail. (A sign-up still waiting for approval does not count: the owner takes its e-mail and the sign-up is removed.) |
| "Cannot open the app database" | The `data` folder is not writable by the API (Linux: `PUID`/`PGID`), or the database was made by a newer version: restore the backup made before the update ([downgrade](update.md#downgrade)). |
| A broken `config/appsettings.json` is named in the log | Fix the JSON, or delete the file: the next start writes a fresh one with every setting commented out. |
| Signed in, but sent back to the sign-in page | The browser keeps no cookies for the site. Allow cookies for it; use the same address (http or https, name or IP) every time. |
| Forgot the owner's password | Change `ADMIN_PASSWORD` in `.env.local`, then `docker compose up -d`. |
| A download never shows up in Downloaded files | Look for it in the log. A download that takes longer than `YtDlp__DownloadTimeoutSeconds` (default two hours) is stopped: raise it, or the rate limit. |
| "port is already allocated" on start | Another program, or a development copy of this app, uses the port. Change `FRONT_PORT` or `HTTPS_PORT` in `.env`, or stop the other one (`docker ps`). |
| "Permission denied" in the log (Linux) | Set `PUID` and `PGID`, then `docker compose up -d`. For old files see the `chown` command in [settings](settings.md#folders-and-their-owner). |
| The page does not open from another device | Allow the two ports in the server's firewall. |
| The browser warns about the certificate | Expected with the self-signed certificate. Use your own: [settings](settings.md#https-certificate). |

Still stuck: the known defects are listed in [known gaps and bugs](../dev/known-gaps-and-bugs.md).
