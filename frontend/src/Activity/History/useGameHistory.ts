import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useGameHistory = (gameId: number, platformId: number | undefined) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: platformId === undefined ? '/history/game' : '/history/port',
    queryParams: {
      gameId,
      platformId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useGameHistory;
