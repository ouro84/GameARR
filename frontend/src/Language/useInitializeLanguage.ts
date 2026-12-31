import { useEffect, useState } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import loadMomentLocale from './loadMomentLocale';

interface LanguageResponse {
  identifier: string;
}

const useLanguage = () => {
  return useApiQuery<LanguageResponse>({
    path: '/localization/language',
    queryOptions: {
      staleTime: Infinity,
      gcTime: Infinity,
    },
  });
};

const useInitializeLanguage = () => {
  const { data, isFetched } = useLanguage();
  const [isInitialized, setIsInitialized] = useState(false);

  useEffect(() => {
    if (isFetched) {
      loadMomentLocale(data?.identifier).then(() => setIsInitialized(true));
    }
  }, [data, isFetched]);

  return { isInitialized };
};

export default useInitializeLanguage;
