import { useMemo } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Game from 'Game/Game';
import useGames from 'Game/useGames';
import sortByProp from 'Utilities/Array/sortByProp';

function useSelectedGamesStats() {
  const { data: allGames } = useGames();
  const { useSelectedIds } = useSelect<Game>();
  const gameIds = useSelectedIds();

  const games = useMemo((): Game[] => {
    const gameList = gameIds.map((id) => {
      return allGames.find((s) => s.id === id);
    }) as Game[];

    return gameList.sort(sortByProp('sortTitle'));
  }, [allGames, gameIds]);

  const { totalContentFileCount, totalSizeOnDisk } = useMemo(() => {
    return games.reduce(
      (acc, { statistics = {} }) => {
        const { contentFileCount = 0, sizeOnDisk = 0 } = statistics;

        acc.totalContentFileCount += contentFileCount;
        acc.totalSizeOnDisk += sizeOnDisk;

        return acc;
      },
      {
        totalContentFileCount: 0,
        totalSizeOnDisk: 0,
      }
    );
  }, [games]);

  return {
    games,
    gameIds,
    totalContentFileCount,
    totalSizeOnDisk,
  };
}

export default useSelectedGamesStats;
