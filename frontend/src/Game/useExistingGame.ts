import { useMemo } from 'react';
import useGames from 'Game/useGames';

function useExistingGame(igdbId: number | undefined) {
  const { data: games = [] } = useGames();

  return useMemo(() => {
    if (igdbId == null) {
      return undefined;
    }

    return games.find((s) => s.igdbId === igdbId);
  }, [igdbId, games]);
}

export default useExistingGame;
