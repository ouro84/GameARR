#!/bin/sh
# Starts GameARR as PUID:PGID with its data in /config.
#
# Only the owner of /config changes, never the one of a folder mounted inside
# it, nor of any other folder: the games keep theirs.
#
# With "docker run --user", the container is not root: it runs as that user,
# ignores PUID and PGID, and changes no owner.

set -eu

log() { echo "entrypoint: $*" >&2; }

fail() {
  log "error: $*"
  exit 1
}

is_number() {
  case "$1" in
    '' | *[!0-9]*) return 1 ;;
  esac
}

take_config() {
  # Leaves out the folders mounted inside /config. The kernel writes a space
  # as \040 in their path, which printf %b reads back.
  set --
  while read -r _ _ _ _ mount _; do
    case "$mount" in
      /config/*) set -- "$@" -path "$(printf '%b' "$mount")" -prune -o ;;
    esac
  done < /proc/self/mountinfo

  find /config "$@" \( ! -user "$PUID" -o ! -group "$PGID" \) -exec chown -h "$PUID:$PGID" {} + \
    || log "warning: cannot give all of /config to $PUID:$PGID"
}

UMASK="${UMASK:-002}"
case "$UMASK" in
  [0-7][0-7][0-7] | 0[0-7][0-7][0-7]) umask "$UMASK" ;;
  *) fail "UMASK must be an octal number such as 002, not '$UMASK'" ;;
esac

if [ -n "${TZ:-}" ] && [ ! -f "/usr/share/zoneinfo/$TZ" ]; then
  log "warning: unknown time zone '$TZ', GameARR uses UTC"
fi

mkdir -p /config 2> /dev/null || fail "/config is missing: mount a folder on it"

if ! mountpoint -q /config; then
  log "warning: no folder is mounted on /config, the data is lost with the container"
fi

set -- /app/GameARR -nobrowser -exitimmediately -data=/config

if [ "$(id -u)" != 0 ]; then
  [ -w /config ] || fail "user $(id -u):$(id -g) cannot write to /config"
  log "running as $(id -u):$(id -g), umask $UMASK"
  exec "$@"
fi

PUID="${PUID:-1000}"
PGID="${PGID:-1000}"
is_number "$PUID" || fail "PUID must be a number, not '$PUID'"
is_number "$PGID" || fail "PGID must be a number, not '$PGID'"

take_config
su-exec "$PUID:$PGID" test -w /config || fail "user $PUID:$PGID cannot write to /config"
log "running as $PUID:$PGID, umask $UMASK"
exec su-exec "$PUID:$PGID" "$@"
