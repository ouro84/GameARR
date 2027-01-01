import { useCallback } from 'react';
import translate from 'Utilities/String/translate';
import { usePlatforms } from './usePlatforms';

// The only place that turns the id of a platform into the name shown to the user
export default function useGetPlatformName() {
  const { data: platforms } = usePlatforms({ staleTime: Infinity });

  return useCallback(
    (platformId: number) =>
      platforms.find(({ id }) => id === platformId)?.name ??
      translate('Unknown'),
    [platforms]
  );
}
