# GameARR and its interface, built from the sources of this repository:
#
#   docker build -f docker/Dockerfile -t gamearr .
#
# BuildKit is required. The first two stages run on the machine that builds and
# compile for the target, so building for another processor does not emulate the
# compilers: only the "apk add" of the last stage needs QEMU.

FROM --platform=$BUILDPLATFORM node:24.19.0-trixie-slim AS ui
WORKDIR /src
COPY package.json yarn.lock .yarnrc ./
# The tag above repeats the version of package.json
RUN node -e 'const { node } = require("./package.json").volta; if (`v${node}` !== process.version) { console.error(`package.json wants node ${node}, this image has ${process.version}`); process.exit(1); }' \
  && yarn install --frozen-lockfile --network-timeout 600000
COPY index.html tsconfig.json vite.config.ts ./
COPY frontend ./frontend
RUN yarn build

# dotnet refuses an SDK older than the one of global.json
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS server
ARG TARGETARCH
# Below 10: from 10 on, the application takes itself for a development build,
# and no longer hides secrets in the output that "docker logs" shows.
ARG VERSION=0.1.0.0
WORKDIR /src
COPY global.json .editorconfig ./
COPY Logo ./Logo
COPY src ./src
# Sonarr.Mono is loaded by name at startup: no project references it.
# The CI job "backend" runs the analyzers.
RUN set -eu; \
  case "$TARGETARCH" in \
    amd64) runtime=linux-musl-x64 ;; \
    arm64) runtime=linux-musl-arm64 ;; \
    *) echo "GameARR has no image for $TARGETARCH" >&2; exit 1 ;; \
  esac; \
  for project in NzbDrone.Console/Sonarr.Console NzbDrone.Mono/Sonarr.Mono; do \
    dotnet publish "src/$project.csproj" \
      --configuration Release \
      --framework net10.0 \
      --runtime "$runtime" \
      --self-contained \
      --output /app \
      -p:SolutionDir=/src/src/ \
      -p:EnableAnalyzers=false \
      -p:AssemblyVersion="$VERSION"; \
  done

FROM alpine:3.24.4
LABEL org.opencontainers.image.title="GameARR" \
      org.opencontainers.image.source="https://github.com/ouro84/GameARR" \
      org.opencontainers.image.licenses="GPL-3.0-only"
# .NET needs libgcc, libstdc++, libssl3 (HTTPS), icu-libs (comparison of titles
# and file names) and tzdata (TZ). SQLite comes with the application.
RUN apk add --no-cache ca-certificates icu-libs libgcc libssl3 libstdc++ su-exec tini tzdata
COPY --from=server /app /app
COPY --from=ui /src/_output/UI /app/UI
COPY COPYRIGHT.md LICENSE.md /app/
COPY --chmod=755 docker/entrypoint.sh docker/healthcheck.sh /usr/local/bin/
ENV DOTNET_RUNNING_IN_CONTAINER=true
WORKDIR /app
EXPOSE 6464
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 CMD ["healthcheck.sh"]
# tini forwards SIGTERM and collects what the scripts of the user leave behind
ENTRYPOINT ["/sbin/tini", "--", "entrypoint.sh"]
