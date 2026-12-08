# The frontend in its own container: the Angular build served by nginx (slice D1).
# The API address comes from API_URL at container start (docker/40-api-config.sh).

FROM node:22-alpine AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npx ng build --configuration production

FROM nginx:alpine AS final
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --chmod=755 docker/40-api-config.sh /docker-entrypoint.d/40-api-config.sh
COPY --from=build /src/dist/utube-front/browser /usr/share/nginx/html
