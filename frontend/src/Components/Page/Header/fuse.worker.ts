// eslint-disable filenames/match-exported

import Fuse from 'fuse.js';
import { SuggestedGame } from './GameSearchInput';

const fuseOptions = {
  shouldSort: true,
  includeMatches: true,
  ignoreLocation: true,
  threshold: 0.3,
  maxPatternLength: 32,
  minMatchCharLength: 1,
  keys: ['title', 'igdbId', 'tags.label'],
};

let games: SuggestedGame[] = [];
let fuse: Fuse<SuggestedGame> | null = null;

function getSuggestions(value: string) {
  const limit = 10;
  let suggestions = [];

  if (value.length === 1) {
    for (let i = 0; i < games.length; i++) {
      const s = games[i];

      if (s.firstCharacter === value.toLowerCase()) {
        suggestions.push({
          item: games[i],
          indices: [[0, 0]],
          matches: [
            {
              value: s.title,
              key: 'title',
            },
          ],
          refIndex: 0,
        });

        if (suggestions.length > limit) {
          break;
        }
      }
    }
  } else {
    fuse ??= new Fuse(games, fuseOptions);
    suggestions = fuse.search(value, { limit });
  }

  return suggestions;
}

onmessage = function (e) {
  if (!e) {
    return;
  }

  if ('games' in e.data) {
    games = e.data.games;
    fuse = null;
    return;
  }

  const { value } = e.data;

  const suggestions = getSuggestions(value);

  const results = {
    value,
    suggestions,
  };

  self.postMessage(results);
};
