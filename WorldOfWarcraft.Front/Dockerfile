# syntax=docker/dockerfile:1
# WorldOfWarcraft front (remote) image: the Angular build (one folder per language) served by nginx on port 80.
# Build context: this folder. APP_ENV picks src/environments/environment.<APP_ENV>.ts (staging or prod).
#   docker build --build-arg APP_ENV=staging --secret id=github_token,env=GITHUB_TOKEN -t gamerscommunity/worldofwarcraft-front .
# The token (read:packages) installs the @gamerscommunity-dev packages from GitHub Packages; it never lands in a layer.

FROM node:22-slim AS build
WORKDIR /app
ARG APP_ENV=prod

COPY package.json package-lock.json .npmrc ./
# Same install as the CI: re-resolve @gamerscommunity-dev integrity from the registry, then a clean install.
RUN --mount=type=secret,id=github_token,env=NODE_AUTH_TOKEN \
    npm install --package-lock-only --ignore-scripts \
    && npm ci

# Blizzard artwork stays out of git (see .gitignore): download it here so the image serves
# public/wow-icons and public/wow-crests. Its own layer, so a rebuild reuses it while the scripts are unchanged.
COPY scripts ./scripts
RUN npm run icons && npm run crests

COPY . .
RUN test -f "src/environments/environment.${APP_ENV}.ts" \
    && cp "src/environments/environment.${APP_ENV}.ts" src/environments/environment.ts \
    && NODE_OPTIONS=--max-old-space-size=4096 npm run build \
    && mv dist/*/browser /site

FROM nginx:1.28-alpine AS final
ARG VERSION=
LABEL org.opencontainers.image.title="gamerscommunity-worldofwarcraft-front" org.opencontainers.image.version="${VERSION}"
COPY nginx.conf /etc/nginx/conf.d/default.conf
# The official image ships the njs module without loading it: it draws the guild crest images.
COPY crest-image/crest-image.mjs /etc/nginx/njs/crest-image.mjs
RUN sed -i '1i load_module modules/ngx_http_js_module.so;' /etc/nginx/nginx.conf && nginx -t
COPY --from=build /site /usr/share/nginx/html
# Read by the administration dashboard of the shell.
RUN printf '{"version":"%s"}\n' "${VERSION}" > /usr/share/nginx/html/version.json
EXPOSE 80
