#!/bin/sh
# Prepares the frontend container before nginx starts: base path (R28), frontend config (R22),
# server certificate (R27) and the proxy configuration.
set -e

# Base path: one leading and no trailing "/", empty for the root (R28).
base=$(printf '%s' "$BASE_PATH" | sed -e 's#^[[:space:]/]*##' -e 's#[[:space:]/]*$##' -e 's#//*#/#g')
if [ -n "$base" ]; then
    if printf '%s' "$base" | grep -q '[^A-Za-z0-9._/-]'; then
        echo "$0: BASE_PATH '$BASE_PATH' may hold only letters, digits, '.', '_', '-' and '/'" >&2
        exit 1
    fi
    base="/$base"
fi

# The site is copied under the base path, so the files on disk match the addresses.
rm -rf /var/www
mkdir -p "/var/www$base"
cp -r /app/site/. "/var/www$base/"
sed -i "s#<base href=\"/\">#<base href=\"$base/\">#" "/var/www$base/index.html"

api="${API_URL:-$base/api}"
printf '{"apiUrl":"%s"}\n' "$api" > "/var/www$base/config.json"
echo "$0: serving at ${base:-/}, API address $api"

# Server certificate: generated only when both files are missing (R27).
tls=/etc/reelnest/tls
# Before INFRA-5 the folder was /etc/udownload/tls; only a user's mount creates it, so it is still read (R89).
old_tls=/etc/udownload/tls
if [ -d "$old_tls" ] && [ ! -f "$tls/server.crt" ] && [ ! -f "$tls/server.key" ]; then
    tls=$old_tls
    echo "$0: config/tls is mounted at $old_tls, the old path: mount it at /etc/reelnest/tls instead" >&2
fi
if [ -f "$tls/server.crt" ] && [ -f "$tls/server.key" ]; then
    echo "$0: using the certificate in config/tls"
elif [ -f "$tls/server.crt" ] || [ -f "$tls/server.key" ]; then
    missing=server.crt
    [ -f "$tls/server.crt" ] && missing=server.key
    echo "$0: config/tls/$missing is missing: add it, or remove the other file to generate both" >&2
    exit 1
else
    names="DNS:localhost,IP:127.0.0.1"
    for host in $(printf '%s' "$CERT_HOSTS" | tr ',' ' '); do
        case "$host" in
            *:*) names="$names,IP:$host" ;;
            *[!0-9.]*) names="$names,DNS:$host" ;;
            *) names="$names,IP:$host" ;;
        esac
    done
    mkdir -p "$tls"
    openssl req -x509 -newkey rsa:2048 -nodes -days 825 -subj /CN=reelnest \
        -addext "subjectAltName=$names" -keyout "$tls/server.key" -out "$tls/server.crt"  2>/dev/null \
        || { echo "$0: could not generate a certificate, check CERT_HOSTS '$CERT_HOSTS'" >&2; rm -f "$tls/server.key" "$tls/server.crt"; exit 1; }
    echo "$0: generated a self-signed certificate for $names"
fi

redirect=""
if [ -n "$base" ]; then
    redirect="    location = $base { return 301 $base/\$is_args\$args; }"
fi
sed -e "s#__BASE_REDIRECT__#$redirect#" -e "s#__BASE__#$base#g" -e "s#__TLS__#$tls#g" \
    /etc/reelnest/nginx.conf.template > /etc/nginx/conf.d/default.conf
