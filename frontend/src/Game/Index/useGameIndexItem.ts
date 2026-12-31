import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import { useGame } from 'Game/useGames';

export function useGameIndexItem(gameId: number) {
  const game = useGame(gameId);

  const isRefreshingGame = useCommandExecuting(CommandNames.RefreshGame, {
    gameIds: [gameId],
  });

  const isSearchingGame = useCommandExecuting(CommandNames.GameSearch, {
    gameId,
  });

  return {
    game,
    isRefreshingGame,
    isSearchingGame,
  };
}

export default useGameIndexItem;
