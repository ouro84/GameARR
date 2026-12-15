#!/bin/bash
# Regenerates src/Sonarr.Api.V5/openapi.json with the Swashbuckle CLI.
#
# Usage: scripts/docs.sh <Windows|Linux|Mac> [architecture] [--no-build]
#
# Without --no-build the script cleans _output and _tests and rebuilds the
# solution in Debug. With --no-build it reuses the build already in
# _output (for example the Release build of scripts/check.sh).
#
# The CLI starts the whole application: database migrations, default user
# and settings. Its data folder is a throwaway folder on Linux and macOS,
# but %ProgramData%\Sonarr on Windows, which the CLI cannot redirect.
set -e

FRAMEWORK="net10.0"
PLATFORM=$1
ARCHITECTURE="x64"
BUILD=true

for arg in "${@:2}"; do
  if [ "$arg" = "--no-build" ]; then
    BUILD=false
  else
    ARCHITECTURE=$arg
  fi
done

if [ "$PLATFORM" = "Windows" ]; then
  RUNTIME="win-$ARCHITECTURE"
elif [ "$PLATFORM" = "Linux" ]; then
  RUNTIME="linux-$ARCHITECTURE"
elif [ "$PLATFORM" = "Mac" ]; then
  RUNTIME="osx-$ARCHITECTURE"
else
  echo "Platform must be provided as first argument: Windows, Linux or Mac"
  exit 1
fi

outputFolder='_output'
testPackageFolder='_tests'

slnFile=src/Sonarr.sln
platform=Posix

if [ "$PLATFORM" = "Windows" ]; then
  application=Sonarr.Console.dll
else
  application=Sonarr.dll
fi

if [ "$BUILD" = true ]; then
  rm -rf $outputFolder
  rm -rf $testPackageFolder

  dotnet clean $slnFile -c Debug
  dotnet clean $slnFile -c Release

  dotnet msbuild -restore $slnFile -p:Configuration=Debug -p:Platform=$platform -p:RuntimeIdentifiers=$RUNTIME -t:PublishAllRids
elif [ ! -f "$outputFolder/$FRAMEWORK/$RUNTIME/$application" ]; then
  echo "$outputFolder/$FRAMEWORK/$RUNTIME/$application not found: build the solution first or drop --no-build"
  exit 1
fi

# --force: the manifest survives a previous run, and "dotnet new" refuses
# to overwrite it otherwise.
dotnet new tool-manifest --force
dotnet tool install --version 10.3.1 Swashbuckle.AspNetCore.Cli

# Stops the CLI and the "_tofile" child process it starts.
stopProcessTree() {
  local pid=$1
  local outputFile=$2

  if [ -r "/proc/$pid/winpid" ] && command -v taskkill >/dev/null; then
    # Git Bash: kill alone would leave the native child running.
    taskkill //F //T //PID "$(cat "/proc/$pid/winpid")" >/dev/null 2>&1 || true
  fi

  if command -v pkill >/dev/null; then
    pkill -f "_tofile --output ./$outputFile" || true
  fi

  kill "$pid" 2>/dev/null || true
  wait "$pid" 2>/dev/null || true
}

generateDocs() {
  local version=$1
  local outputFile=$2
  local timeout=300
  local log dataFolder pid waited=0

  log=$(mktemp)
  dataFolder=$(mktemp -d)

  # Remove the openapi.json file so we can check if it was created
  rm -f $outputFile

  # The application keeps running once the file is written: wait for the
  # CLI's success line, then stop it. No browser, and on Linux and macOS
  # a throwaway data folder (XDG_CONFIG_HOME is ignored on Windows).
  Sonarr__App__LaunchBrowser=false XDG_CONFIG_HOME="$dataFolder" \
    dotnet tool run swagger tofile --output ./$outputFile "$outputFolder/$FRAMEWORK/$RUNTIME/$application" $version > "$log" 2>&1 &
  pid=$!

  until grep -q "successfully written" "$log" || ! kill -0 "$pid" 2>/dev/null || [ "$waited" -ge "$timeout" ]; do
    sleep 1
    waited=$((waited + 1))
  done

  stopProcessTree "$pid" "$outputFile"
  rm -rf "$dataFolder"

  if ! grep -q "successfully written" "$log" || [ ! -f $outputFile ]; then
    cat "$log"
    rm -f "$log"
    echo "$outputFile not written after ${waited}s (timeout ${timeout}s), see the log above"
    exit 1
  fi

  grep "successfully written" "$log"
  rm -f "$log"
}

generateDocs v5 src/Sonarr.Api.V5/openapi.json

exit 0
