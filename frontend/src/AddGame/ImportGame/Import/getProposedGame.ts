import Game from 'Game/Game';
import { LibraryElement } from '../useLibraryFolder';

function cleanTitle(title: string) {
  return title.toLowerCase().replace(/[^\p{L}\p{N}]/gu, '');
}

// The results come in order of relevance. Among those with the title of the element, or else among all of them,
// the platform then the year decide. A result does not always list all the platforms of its Game: the first one
// remains when none matches, and the server has the last word.
function getProposedGame(
  games: readonly Game[],
  { title, year }: Pick<LibraryElement, 'title' | 'year'>,
  platformId: number
): Game | undefined {
  const elementTitle = cleanTitle(title);
  const sameTitleGames = games.filter(
    (game) => cleanTitle(game.title) === elementTitle
  );

  const candidates = sameTitleGames.length ? sameTitleGames : games;
  const isOnPlatform = (game: Game) =>
    game.ports.some((port) => port.platformId === platformId);
  const isSameYear = (game: Game) => year != null && game.year === year;

  return (
    candidates.find((game) => isOnPlatform(game) && isSameYear(game)) ??
    candidates.find(isOnPlatform) ??
    candidates.find(isSameYear) ??
    candidates[0]
  );
}

export default getProposedGame;
