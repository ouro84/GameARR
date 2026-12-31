#!/usr/bin/env bash
# Counts lines still using Sonarr's domain terms (series, season, episode)
# per module. See docs/adr/0001-fork-de-sonarr.md: the total must reach 0
# before the v1 release.
#
# Usage: scripts/legacy-terms.sh [--total]
#   --total  print only the total line count (for CI)

set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

PATTERN='series|season|episode'

# Paths allowed to keep the legacy terms: license, upstream credits, and real
# responses of remote services, where the words are those of the service.
EXCLUDES=(
  ':!LICENSE.md'
  ':!COPYRIGHT.md'
  ':!scripts/legacy-terms.sh'
  ':!src/NzbDrone.Core.Test/Files/Igdb'
  ':!src/NzbDrone.Core.Test/Files/Indexers/TorrentRss/ShowRSS.info.xml'
  ':!src/NzbDrone.Core.Test/Files/Indexers/Torznab/torznab_game_caps.xml'
)

# Anchors of the Sonarr wiki: another name would break the link.
WIKI_ANCHORS='#series-mount-ro|#how-does-sonarr-find-episodes'

# One "path:count" line per file.
counts=$(git grep -n -i -E "$PATTERN" -- src frontend "${EXCLUDES[@]}" \
  | grep -v -E "$WIKI_ANCHORS" | cut -d: -f1 | uniq -c | awk '{print $2 ":" $1}' || true)

if [[ "${1:-}" == "--total" ]]; then
  echo "$counts" | awk -F: '{t += $NF} END {print t + 0}'
  exit 0
fi

# Module = project/subfolder for backend, frontend/src/<folder> for frontend.
echo "$counts" | awk -F: '
  NF < 2 { next }
  {
    n = split($1, a, "/")
    if (a[1] == "frontend") key = "frontend/" a[3]
    else if (n > 3)         key = a[2] "/" a[3]
    else                    key = a[2]
    lines[key] += $NF; files[key]++; total += $NF
  }
  END {
    for (k in lines) printf "%7d lines %5d files  %s\n", lines[k], files[k], k
    printf "%7d lines total\n", total > "/dev/stderr"
  }' | sort -rn
