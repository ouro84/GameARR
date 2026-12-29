import useApiQuery from 'Helpers/Hooks/useApiQuery';
import History from 'typings/History';

const DEFAULT_HISTORY: History[] = [];

const useContentHistory = (contentId: number) => {
  const { data, ...result } = useApiQuery<History[]>({
    path: '/history/content',
    queryParams: {
      contentId,
    },
  });

  return {
    data: data ?? DEFAULT_HISTORY,
    ...result,
  };
};

export default useContentHistory;
