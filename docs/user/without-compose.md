# Run without Compose

The same app with plain `docker` (23 or newer, with Buildx). No single image holds the whole app: it runs as two containers, the API and the frontend.

`docker` does not read `.env` for ports, folders or the user, so change those in the commands: ports are the left side of `-p`, folders the left side of `-v`, and the user is `1654:1654` (on Linux use your `id -u`:`id -g` in both places). `.env.local` is read only by Compose: add `--env-file .env.local` after `--env-file .env` when you have one.

## Build and prepare

```powershell
docker build -t reelnest-api -f ReelNest.Api/Dockerfile .
```

```powershell
docker build -t reelnest-web ReelNest.Web
```

```powershell
docker network create reelnest
```

Create the folders and give them to the user:

```powershell
docker run --rm -v "${PWD}/download:/mnt/downloads" -v "${PWD}/cookies:/mnt/cookies" -v "${PWD}/config:/mnt/config" -v "${PWD}/data:/mnt/data" alpine:3 sh -c "mkdir -p /mnt/data/cache /mnt/config/tls && chown 1654:1654 /mnt/downloads /mnt/data && chown -R 1654:1654 /mnt/cookies /mnt/config /mnt/data/cache"
```

## Run

The API reads `.env`, which passes the sign-in and `YtDlp__*` settings to it.

```powershell
docker run -d --name reelnest-api --network reelnest --network-alias reelnest-api --restart unless-stopped --user 1654:1654 --env-file .env -e HOME=/home/app -e XDG_CACHE_HOME=/home/app/data/cache -v "${PWD}/download:/home/app/downloads" -v "${PWD}/cookies:/home/app/cookies" -v "${PWD}/config:/home/app/config" -v "${PWD}/data:/home/app/data" reelnest-api
```

The API container must be reachable as `reelnest-api` on the network (its name, and `--network-alias reelnest-api` above): the proxy looks for that name. For a base path or certificate names add `-e BASE_PATH=/reelnest` or `-e CERT_HOSTS=192.168.1.10` to the next command.

```powershell
docker run -d --name reelnest-web --network reelnest --restart unless-stopped -p 64200:80 -p 64243:443 -v "${PWD}/config/tls:/etc/reelnest/tls" reelnest-web
```

Logs: `docker logs -f reelnest-api`. To update: `git pull`, build again, remove the containers and run them again ([update](update.md) applies otherwise).

From before the rename to ReelNest: remove the old containers and network first (`docker rm -f utubefront utuberest`, `docker network rm udownload`), then build and run as above. The old images can go: `docker rmi utubefront utuberest`.

The certificate folder used to be mounted at `/etc/udownload/tls`. A `docker run` that still mounts it there keeps working: the web container uses that folder while `/etc/reelnest/tls` is empty, and its log asks you to move the mount (`-v "${PWD}/config/tls:/etc/reelnest/tls"`).

## Stop and remove

```powershell
docker rm -f reelnest-web reelnest-api
```

```powershell
docker network rm reelnest
```

Images, if you no longer need them: `docker rmi reelnest-web reelnest-api`. Your files stay.
