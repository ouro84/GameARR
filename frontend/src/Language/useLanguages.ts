import { useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Language from 'Language/Language';

interface LanguageFilter {
  [key: string]: boolean | undefined;
  Any: boolean;
  Original?: boolean;
  Unknown?: boolean;
}

const PATH = '/language';

export const useLanguages = () => {
  return useApiQuery<Language[]>({
    path: PATH,
    queryOptions: {
      gcTime: Infinity,
      staleTime: Infinity,
    },
  });
};

export const useFilteredLanguages = (
  excludeLanguages: LanguageFilter = { Any: true }
) => {
  const { data, isFetching, isFetched, error } = useLanguages();

  const filteredItems = useMemo(() => {
    if (!data) {
      return [];
    }

    return data.filter((lang) => !excludeLanguages[lang.name]);
  }, [data, excludeLanguages]);

  return {
    data: filteredItems,
    isFetching,
    isFetched,
    error,
  };
};
