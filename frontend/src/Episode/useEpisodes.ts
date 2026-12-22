import { keepPreviousData } from '@tanstack/react-query';
import { useEffect, useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import Episode from './Episode';
import { useEpisodeOptions } from './episodeOptionsStore';
import { setEpisodeQueryKey } from './useEpisode';

const DEFAULT_EPISODES: Episode[] = [];

interface SeriesEpisodes {
  gameId: number;
}

interface SeasonEpisodes {
  gameId: number | undefined;
  platformId: number | undefined;
  isSelection: boolean;
}

interface EpisodeIds {
  contentIds: number[];
}

interface EpisodeFileId {
  contentFileId: number;
}

export type EpisodeFilter =
  | SeriesEpisodes
  | SeasonEpisodes
  | EpisodeIds
  | EpisodeFileId;

interface UseEpisodesOptions {
  keepPreviousData?: boolean;
}

const useEpisodes = (
  params: EpisodeFilter,
  options: UseEpisodesOptions = {}
) => {
  const setQueryKey = !('isSelection' in params);

  const { isPlaceholderData, queryKey, ...result } = useApiQuery<Episode[]>({
    path: '/content',
    queryParams:
      'isSelection' in params
        ? {
            gameId: params.gameId,
            platformId: params.platformId,
          }
        : { ...params },
    queryOptions: {
      enabled:
        ('gameId' in params && params.gameId !== undefined) ||
        ('contentIds' in params && params.contentIds?.length > 0) ||
        ('contentFileId' in params && params.contentFileId !== undefined),
      placeholderData: options.keepPreviousData ? keepPreviousData : undefined,
    },
  });

  useEffect(() => {
    if (setQueryKey && !isPlaceholderData) {
      setEpisodeQueryKey('episodes', queryKey);
    }
  }, [setQueryKey, isPlaceholderData, queryKey]);

  return {
    ...result,
    isPlaceholderData,
    queryKey,
    data: result.data ?? DEFAULT_EPISODES,
  };
};

export default useEpisodes;

export const useSeasonEpisodes = (seriesId: number, seasonNumber: number) => {
  const { data, ...result } = useEpisodes({ gameId: seriesId });
  const { sortKey, sortDirection } = useEpisodeOptions();

  const seasonEpisodes = useMemo(() => {
    const { data: seasonEpisodes } = clientSideFilterAndSort(
      data.filter((episode) => episode.platformId === seasonNumber),
      {
        sortKey,
        sortDirection,
      }
    );

    return seasonEpisodes;
  }, [data, seasonNumber, sortKey, sortDirection]);

  return {
    ...result,
    data: seasonEpisodes,
  };
};
