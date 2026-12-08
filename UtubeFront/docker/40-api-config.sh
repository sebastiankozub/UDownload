#!/bin/sh
# Writes the frontend config from API_URL before nginx starts (slice D1, R22).
# Without API_URL the config.json shipped in the image stays.
set -e

if [ -n "$API_URL" ]; then
    printf '{"apiUrl":"%s"}\n' "$API_URL" > /usr/share/nginx/html/config.json
    echo "$0: API address set to $API_URL"
fi
