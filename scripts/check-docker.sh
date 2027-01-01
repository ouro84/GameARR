#!/usr/bin/env bash
# Checks a GameARR image as a user would run it. Run by the CI jobs "docker"
# and "docker-arm64". Needs Linux, Docker, curl and python3.
#
# Usage: scripts/check-docker.sh <image>
#
# No request leaves the machine: docker/tests/import_game.py answers in place
# of Twitch and IGDB, and is also the proxy of the application.

set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

image="${1:?usage: $0 <image>}"

# Not the defaults of the image, nor the user who runs this script
puid=1234
pgid=2345
umask=027

igdb_port=18080
client_id="checkclientid$RANDOM$RANDOM"
client_secret="checkclientsecret$RANDOM$RANDOM"

container="gamearr-check-$$"
context_image="gamearr-check-context-$$"
env_canary="docker/.env.check-$$"
work=$(mktemp -d)

step() { printf '\n==> %s\n' "$*"; }

fail() {
  echo "error: $*" >&2
  exit 1
}

cleanup() {
  local status=$?
  if [[ $status -ne 0 ]]; then
    echo "---- last lines of the container" >&2
    docker logs --tail 80 "$container" >&2 || true
  fi
  docker rm -f "$container" > /dev/null 2>&1 || true
  docker image rm -f "$context_image" > /dev/null 2>&1 || true
  rm -f "$env_canary"
  # Its files belong to the user of the container
  docker run --rm --entrypoint sh -v "$work:/work" "$image" -c 'find /work -mindepth 1 -delete' || true
  rmdir "$work" || true
}
trap cleanup EXIT

expect() {
  local what=$1 actual=$2 expected=$3
  [[ "$actual" == "$expected" ]] || fail "$what: expected '$expected', got '$actual'"
  echo "ok: $what: $actual"
}

in_container() { docker exec "$container" "$@"; }

wait_until_healthy() {
  local status
  for _ in $(seq 120); do
    status=$(docker inspect --format '{{.State.Status}} {{.State.Health.Status}}' "$container")
    case "$status" in
      "running healthy")
        echo "ok: the container is healthy"
        return
        ;;
      running*) sleep 1 ;;
      *) fail "the container is '$status'" ;;
    esac
  done
  fail "the container is still '$status' after two minutes"
}

# As the README and docker/compose.example.yml do, with unusual values
start() {
  docker run --detach --name "$container" \
    --publish 127.0.0.1::6464 \
    --add-host host.docker.internal:host-gateway \
    --health-interval 2s \
    --env PUID=$puid --env PGID=$pgid --env UMASK=$umask --env TZ=Europe/Paris \
    --env IGDB_CLIENT_ID="$client_id" --env IGDB_CLIENT_SECRET="$client_secret" \
    --env IGDB_TOKEN_URL="http://host.docker.internal:$igdb_port/token" \
    --env IGDB_GAMES_URL="http://host.docker.internal:$igdb_port/games" \
    --env HTTP_PROXY="http://host.docker.internal:$igdb_port" \
    --env HTTPS_PROXY="http://host.docker.internal:$igdb_port" \
    --env NO_PROXY=host.docker.internal \
    --env GAMEARR__LOG__LEVEL=trace --env GAMEARR__LOG__CONSOLELEVEL=trace \
    --volume "$work/config:/config" \
    --volume "$work/data:/data" \
    --volume "$work/games:/config/my games" \
    "$image" > /dev/null
  wait_until_healthy
  url="http://$(docker port "$container" 6464/tcp | head -n 1)"
}

stop() {
  local started=$SECONDS
  docker stop --time 30 "$container" > /dev/null
  expect "exit code after docker stop" "$(docker inspect --format '{{.State.ExitCode}}' "$container")" 0
  [[ $((SECONDS - started)) -lt 20 ]] || fail "docker stop took $((SECONDS - started)) seconds"
  save_logs
  grep -q "GameARR has shut down completely" "$work/container.log" || fail "the log does not show a clean stop"
  echo "ok: stopped in $((SECONDS - started)) seconds, with a clean stop in the log"
}

save_logs() { docker logs "$container" > "$work/container.log" 2>&1; }

read_json() { python3 -c 'import json, sys; print(eval(sys.argv[1], {"data": json.load(sys.stdin)}))' "$1"; }

api() { curl --silent --show-error --fail --max-time 30 --header "X-Api-Key: $api_key" "$url$1"; }

step "Build context"
# Docker reads .env next to a compose file, so one in docker/ is likely
touch "$env_canary"
docker build --quiet --tag "$context_image" --file - . > /dev/null << 'DOCKERFILE'
FROM alpine:3.24.4
COPY . /context
DOCKERFILE
expect "files sent to Docker" \
  "$(docker run --rm "$context_image" ls -A /context | LC_ALL=C sort | xargs)" \
  ".editorconfig .yarnrc COPYRIGHT.md LICENSE.md Logo docker frontend global.json index.html package.json src tsconfig.json vite.config.ts yarn.lock"
expect "secrets and build results sent to Docker" \
  "$(docker run --rm "$context_image" find /context -name '.env*' -o -name node_modules -o -name bin -o -name obj)" ""

step "Example of docker compose"
IGDB_CLIENT_ID=id IGDB_CLIENT_SECRET=secret docker compose --file docker/compose.example.yml config --quiet
echo "ok: the example is valid"
if (unset IGDB_CLIENT_ID IGDB_CLIENT_SECRET; docker compose --file docker/compose.example.yml config --quiet) 2> "$work/compose.log"; then
  fail "docker compose accepts the example without the IGDB keys"
fi
grep -q "IGDB_CLIENT_ID" "$work/compose.log" || fail "docker compose does not name the missing key: $(cat "$work/compose.log")"
echo "ok: a missing IGDB key is named"

step "Start"
# The folders and the files of the host belong to the user of this script
mkdir -p "$work/config" "$work/games" "$work/data/downloads" "$work/data/library/ps2"
echo old > "$work/config/old file.txt"
echo known > "$work/games/known.iso"
echo known > "$work/data/library/ps2/known.iso"
chmod -R a+rwX "$work/data"
start

step "Application"
api_key=$(in_container sed -n 's:.*<ApiKey>\(.*\)</ApiKey>.*:\1:p' /config/config.xml)
expect "/ping" "$(curl --silent --fail "$url/ping" | read_json 'data["status"]')" OK
expect "sign-in page" "$(curl --silent --output /dev/null --write-out '%{http_code}' "$url/login")" 200
status=$(api /api/v5/system/status)
# Otherwise docker logs shows secrets: see VERSION in docker/Dockerfile
expect "production build" "$(read_json 'data["isProduction"]' <<< "$status")" True
expect "container detected" "$(read_json 'data["isDocker"]' <<< "$status")" True
expect "time zone" "$(in_container date +%Z | grep -cE '^CES?T$')" 1

step "First account"
# The application creates it a few seconds after its first answer
password=
for _ in $(seq 30); do
  save_logs
  password=$(sed -n "s/.*created 'gamearr' with the password: \([^ ]*\).*/\1/p" "$work/container.log")
  [[ -z "$password" ]] || break
  sleep 1
done
[[ -n "$password" ]] || fail "docker logs does not show the generated password"
redirect=$(curl --silent --output /dev/null --write-out '%{redirect_url}' \
  --data-urlencode username=gamearr --data-urlencode "password=$password" "$url/login")
expect "sign in with the password of docker logs" "$redirect" "$url/"

step "Import of a downloaded game"
# The download client runs as the same user, in the same volume
in_container su-exec $puid:$pgid sh -c 'head -c 1048576 /dev/zero > "/data/downloads/Project Zero.iso"'
file=$(python3 docker/tests/import_game.py --url "$url" --api-key "$api_key" --igdb-port $igdb_port \
  --client-id "$client_id" --client-secret "$client_secret" \
  --library /data/library/ps2 --download "/data/downloads/Project Zero.iso")
case "$file" in
  "/data/library/ps2/Fatal Frame"*.iso) echo "ok: imported as $file" ;;
  *) fail "unexpected place for the imported game: '$file'" ;;
esac
expect "owner, size and links of the imported game" "$(in_container stat -c '%u:%g %s %h' "$file")" "$puid:$pgid 1048576 2"

step "Owners and permissions"
host_user="$(id -u):$(id -g)"
expect "files of /config with another owner" \
  "$(in_container find /config -path '/config/my games' -prune -o \( ! -user $puid -o ! -group $pgid \) -print)" ""
expect "folder created by the application" "$(in_container stat -c %a /config/logs)" 750
expect "file created by the application" "$(in_container stat -c %a /config/logs/gamearr.txt)" 640
expect "database" "$(in_container stat -c %a /config/gamearr.db)" 640
expect "games mounted in /config" "$(in_container stat -c %u:%g "/config/my games/known.iso")" "$host_user"
expect "games already in the library" "$(in_container stat -c %u:%g /data/library/ps2/known.iso)" "$host_user"
expect "folder of a platform" "$(in_container stat -c %u:%g /data/library/ps2)" "$host_user"

step "Stop"
stop
docker cp --quiet "$container:/config" "$work/copy"
python3 - "$work/copy/gamearr.db" << 'PYTHON'
import sqlite3, sys

database = sqlite3.connect(sys.argv[1])
assert database.execute("PRAGMA integrity_check").fetchall() == [("ok",)]
assert database.execute("SELECT COUNT(*) FROM Games").fetchone() == (1,)
print("ok: the database is sound and holds the game")
PYTHON

step "Secrets"
# In trace, the most talkative level
for secret in "$client_id" "$client_secret" accesstoken1; do
  if grep -q -- "$secret" "$work/container.log"; then
    fail "docker logs shows $secret"
  fi
  if grep -rq -- "$secret" "$work/copy"; then
    fail "/config holds $secret: $(grep -rl -- "$secret" "$work/copy" | xargs)"
  fi
done
echo "ok: the IGDB keys are neither in docker logs nor in /config"
{ docker history --no-trunc "$image"; docker image inspect "$image"; } > "$work/image.log"
if grep -q "IGDB_" "$work/image.log"; then
  fail "the image names an IGDB key"
fi
echo "ok: the image holds no IGDB key"

step "New container on the same folders"
docker rm "$container" > /dev/null
start
expect "games after the change of container" "$(api /api/v5/game | read_json '[g["title"] for g in data]')" "['Fatal Frame']"
stop
docker rm "$container" > /dev/null

step "docker run --user, another port and a URL base, without the IGDB keys"
mkdir "$work/user"
run_as_user() {
  docker run "$@" --name "$container" --user $puid:$pgid \
    --publish 127.0.0.1::7000 --health-interval 2s \
    --env GAMEARR__SERVER__PORT=7000 --env GAMEARR__SERVER__URLBASE=/games \
    --env GAMEARR__AUTH__INITIALPASSWORD=chosenpassword \
    --volume "$work/user:/config" "$image"
}
if run_as_user > "$work/refusal.log" 2>&1; then
  fail "the container starts although it cannot write to /config"
fi
grep -q "user $puid:$pgid cannot write to /config" "$work/refusal.log" || fail "unclear refusal: $(cat "$work/refusal.log")"
echo "ok: $(cat "$work/refusal.log")"
docker rm "$container" > /dev/null

chmod a+rwx "$work/user"
run_as_user --detach > /dev/null
wait_until_healthy
url="http://$(docker port "$container" 7000/tcp | head -n 1)/games"
api_key=$(in_container sed -n 's:.*<ApiKey>\(.*\)</ApiKey>.*:\1:p' /config/config.xml)
expect "owner of the database" "$(in_container stat -c %u:%g /config/gamearr.db)" "$puid:$pgid"
# The first health checks run after the first answer
missing_keys=0
for _ in $(seq 30); do
  missing_keys=$(api /api/v5/health | read_json '[h["reason"] for h in data].count("igdbKeysMissing")')
  [[ "$missing_keys" == 0 ]] || break
  sleep 1
done
expect "warnings about the missing IGDB keys" "$missing_keys" 1
stop
if grep -q -e chosenpassword -e "with the password:" "$work/container.log"; then
  fail "docker logs shows the chosen password"
fi
echo "ok: the chosen password is not in docker logs"

printf '\nAll checks passed.\n'
