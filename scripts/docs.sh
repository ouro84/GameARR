#!/bin/bash
# Regenerates src/Sonarr.Api.V5/openapi.json with the Swashbuckle CLI.
#
# Usage: scripts/docs.sh <Windows|Linux|Mac> [architecture] [--no-build]
#
# Without --no-build the script cleans _output and _tests and rebuilds the
# solution in Debug. With --no-build it reuses the build already in
# _output (for example the Release build of scripts/check.sh).
#
# The CLI builds the host through SwaggerHostFactory (src/NzbDrone.Console)
# without starting the application, in a throwaway data folder that the
# script deletes on exit.
set -e

FRAMEWORK="net10.0"
PLATFORM=$1
ARCHITECTURE="x64"
BUILD=true

for arg in "${@:2}"; do
  if [ "$arg" = "--no-build" ]; then
    BUILD=false
  elif [[ "$arg" == -* ]]; then
    echo "Unknown option: $arg (usage: scripts/docs.sh <Windows|Linux|Mac> [architecture] [--no-build])"
    exit 1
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
  application=GameARR.Console.dll
else
  application=GameARR.dll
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

# Throwaway data folder for SwaggerHostFactory, deleted on every exit.
dataFolder=$(mktemp -d)
trap 'rm -rf "$dataFolder"' EXIT
trap 'exit 130' INT TERM

if command -v cygpath >/dev/null; then
  # Git Bash: GameARR only accepts Windows paths with backslashes.
  GAMEARR_OPENAPI_DATA_FOLDER=$(cygpath -w "$dataFolder")
else
  GAMEARR_OPENAPI_DATA_FOLDER=$dataFolder
fi
export GAMEARR_OPENAPI_DATA_FOLDER

generateDocs() {
  local version=$1
  local outputFile=$2

  # Remove the openapi.json file so we can check if it was created
  rm -f $outputFile

  dotnet tool run swagger tofile --output ./$outputFile "$outputFolder/$FRAMEWORK/$RUNTIME/$application" $version

  if [ ! -f $outputFile ]; then
    echo "$outputFile not found, check logs for errors"
    exit 1
  fi
}

generateDocs v5 src/Sonarr.Api.V5/openapi.json

exit 0
