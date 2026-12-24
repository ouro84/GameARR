import { useMemo } from 'react';
import useGames from 'Game/useGames';

function useExistingGame(tvdbId: number | undefined) {
  const { data: games = [] } = useGames();

  return useMemo(() => {
    if (tvdbId == null) {
      return undefined;
    }

    return games.find((s) => s.tvdbId === tvdbId);
  }, [tvdbId, games]);
}

export default useExistingGame;
