#!/usr/bin/env bash
# Replays the CI (.github/workflows/ci.yml) locally. Run it before marking
# a pull request "ready": a red CI run costs a round trip.
#
# Usage: scripts/check.sh [backend|frontend|all]   (default: all)
#
# On Windows (Git Bash) the backend builds for win-x64 and skips LINUX
# tests; on Linux and macOS it builds for linux-x64 like the CI.

set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

target="${1:-all}"
framework=net10.0

step() { printf '\n==> %s\n' "$*"; }

find_dotnet() {
  if command -v dotnet >/dev/null 2>&1; then
    echo dotnet
  elif [[ -x "$HOME/.dotnet/dotnet" || -x "$HOME/.dotnet/dotnet.exe" ]]; then
    echo "$HOME/.dotnet/dotnet"
  else
    echo "error: dotnet SDK not found (see global.json for the version)" >&2
    exit 1
  fi
}

find_yarn() {
  if command -v yarn >/dev/null 2>&1; then
    echo yarn
  elif command -v corepack >/dev/null 2>&1; then
    echo "corepack yarn"
  else
    echo "error: yarn not found (install Node.js with corepack, see package.json)" >&2
    exit 1
  fi
}

check_backend() {
  local dotnet platform runtime excluded_os
  dotnet=$(find_dotnet)

  case "$(uname -s)" in
    MINGW*|MSYS*|CYGWIN*) platform=Windows; runtime=win-x64; excluded_os=LINUX ;;
    *)                    platform=Posix;   runtime=linux-x64; excluded_os=WINDOWS ;;
  esac

  step "Backend build ($runtime), analyzers as errors"
  "$dotnet" msbuild -restore src/Sonarr.sln \
    -p:Configuration=Release \
    -p:Platform=$platform \
    -p:SelfContained=true \
    -p:RuntimeIdentifiers=$runtime \
    -p:EnableWindowsTargeting=true \
    -t:PublishAllRids

  # Only the tests take the machine-wide lock: a build may run next to
  # another worktree's tests.
  step "Backend unit tests"
  (
    test_lock="$PWD/scripts/test-lock.sh"
    cd "_tests/$framework/$runtime/publish"
    [[ "$platform" == Posix ]] && chmod +x Sonarr.Test.Dummy ffprobe
    bash "$test_lock" "$dotnet" test ./Sonarr.*.Test.dll \
      --filter "TestCategory!=ManualTest&TestCategory!=$excluded_os&TestCategory!=IntegrationTest&TestCategory!=AutomationTest"

    step "Backend integration tests"
    bash "$test_lock" "$dotnet" test ./Sonarr.Integration.Test.dll --filter "TestCategory=IntegrationTest"
  )

  # The CI job builds in Debug; the Release build above yields the same
  # file byte for byte (measured, see AGENTS.md), so reuse it.
  step "OpenAPI document up to date"
  bash scripts/check-openapi.sh --no-build
}

check_frontend() {
  local yarn
  yarn=$(find_yarn)

  step "Frontend install"
  $yarn install --frozen-lockfile --prefer-offline
  step "Frontend lint"
  $yarn lint
  step "Frontend stylelint"
  $yarn stylelint
  step "Frontend typecheck"
  $yarn typecheck
  step "Frontend build"
  $yarn build
}

case "$target" in
  backend)  check_backend ;;
  frontend) check_frontend ;;
  all)      check_backend; check_frontend ;;
  *) echo "usage: $0 [backend|frontend|all]" >&2; exit 2 ;;
esac

step "Legacy terms: $(bash scripts/legacy-terms.sh --total) lines (target 0 before v1)"
echo "All checks passed."
