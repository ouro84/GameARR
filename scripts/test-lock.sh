#!/usr/bin/env bash
# Runs a command while holding the machine-wide test lock.
#
# Two test suites must never run at once on one machine: the tests assert
# on logs and share resources (see AGENTS.md). Sessions and sub-agents
# that work in separate worktrees go through this script for every
# `dotnet test`. scripts/check.sh already uses it for its unit tests, so
# never wrap scripts/check.sh in it: the inner call would wait forever.
#
# Usage: scripts/test-lock.sh <command> [args...]
#
# The lock is a directory, because mkdir is atomic. It holds the PID of
# its owner, so a lock left behind by a killed process is taken over.
# GAMEARR_TEST_LOCK overrides its path.

set -euo pipefail

if [[ $# -eq 0 ]]; then
  echo "usage: $0 <command> [args...]" >&2
  exit 2
fi

lock="${GAMEARR_TEST_LOCK:-${TMPDIR:-/tmp}/gamearr-test.lock}"
poll_seconds=10

owner_of() { cat "$1/pid" 2>/dev/null || true; }

# Moves the lock aside before deleting it: the rename is atomic, so two
# waiters cannot both take over, and a lock that changed hands in between
# is put back.
take_over() {
  local seen_owner=$1 aside="$lock.stale.$$"
  mv "$lock" "$aside" 2>/dev/null || return 0
  if [[ "$(owner_of "$aside")" == "$seen_owner" ]]; then
    rm -rf "$aside"
  else
    mv "$aside" "$lock"
  fi
}

# A lock with no PID belongs to a process that is between its mkdir and
# its PID write, or that died there: it counts as abandoned once it is
# more than a minute old.
is_abandoned() {
  local owner=$1
  if [[ -n "$owner" ]]; then
    ! kill -0 "$owner" 2>/dev/null
  else
    [[ -n "$(find "$lock" -maxdepth 0 -mmin +1 2>/dev/null)" ]]
  fi
}

announced=false
until mkdir "$lock" 2>/dev/null; do
  owner=$(owner_of "$lock")
  if is_abandoned "$owner"; then
    echo "test-lock: taking over the lock left by ${owner:-an unknown process}" >&2
    take_over "$owner"
    continue
  fi
  if [[ "$announced" == false ]]; then
    echo "test-lock: waiting for the test lock held by ${owner:-a starting process} ($lock)" >&2
    announced=true
  fi
  sleep "$poll_seconds"
done

echo $$ > "$lock/pid"
trap 'rm -rf "$lock"' EXIT

"$@"
