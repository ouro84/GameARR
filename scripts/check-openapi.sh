#!/usr/bin/env bash
# Regenerates src/Sonarr.Api.V5/openapi.json with scripts/docs.sh and fails
# if it differs from the committed file. Run by the CI job "openapi" and by
# scripts/check.sh. On failure, commit the regenerated file.
#
# Usage: scripts/check-openapi.sh [--no-build]
#   --no-build  reuse the build in _output instead of a clean Debug build

set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

file=src/Sonarr.Api.V5/openapi.json

if ! command -v dotnet >/dev/null 2>&1; then
  if [[ -x "$HOME/.dotnet/dotnet" || -x "$HOME/.dotnet/dotnet.exe" ]]; then
    export PATH="$HOME/.dotnet:$PATH"
  else
    echo "error: dotnet SDK not found (see global.json for the version)" >&2
    exit 1
  fi
fi

# Same runtime as scripts/check.sh, so that --no-build finds its build.
case "$(uname -s)" in
  MINGW*|MSYS*|CYGWIN*) platform=Windows ;;
  *)                    platform=Linux ;;
esac

bash scripts/docs.sh "$platform" x64 "$@"

if ! git diff --quiet HEAD -- "$file"; then
  git diff --stat HEAD -- "$file"
  git diff HEAD -- "$file" | sed -n '1,200p'
  echo "error: $file is out of date: commit the regenerated file." >&2
  exit 1
fi

echo "$file is up to date."
