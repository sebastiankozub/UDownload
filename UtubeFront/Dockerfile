# The frontend container: nginx serves the Angular build and is the proxy to the API (slices D1, D3).
# docker/40-udownload.sh prepares base path, frontend config and certificate at container start.

FROM node:22-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build --configuration production

FROM nginx:alpine AS final
# openssl generates the self-signed server certificate on first start.
RUN apk add --no-cache openssl
COPY docker/nginx.conf.template /etc/udownload/nginx.conf.template
COPY --chmod=755 docker/40-udownload.sh /docker-entrypoint.d/40-udownload.sh
COPY --from=build /src/dist/utube-front/browser /app/site
EXPOSE 80 443
