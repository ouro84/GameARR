import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import useGameQualityProfile from 'Game/useGameQualityProfile';
import { useGame } from 'Game/useGames';

export function useGameIndexItem(gameId: number) {
  const game = useGame(gameId);
  const qualityProfile = useGameQualityProfile(game);

  const isRefreshingGame = useCommandExecuting(CommandNames.RefreshSeries, {
    gameIds: [gameId],
  });

  const isSearchingGame = useCommandExecuting(CommandNames.GameSearch, {
    gameId,
  });

  return {
    game,
    qualityProfile,
    isRefreshingGame,
    isSearchingGame,
  };
}

export default useGameIndexItem;
