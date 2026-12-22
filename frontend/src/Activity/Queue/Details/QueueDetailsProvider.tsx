import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Queue from 'typings/Queue';

interface EpisodeDetails {
  contentIds: number[];
}

interface SeriesDetails {
  gameId: number;
}

interface AllDetails {
  all: boolean;
}

type QueueDetailsFilter = AllDetails | EpisodeDetails | SeriesDetails;

const QueueDetailsContext = createContext<ReadonlyArray<Queue> | undefined>(
  undefined
);

const HasQueueDetailsContext = createContext(false);

export default function QueueDetailsProvider({
  children,
  ...filter
}: PropsWithChildren<QueueDetailsFilter>) {
  const { data } = useApiQuery<Queue[]>({
    path: '/queue/details',
    queryParams: { ...filter },
    queryOptions: {
      enabled: Object.keys(filter).length > 0,
    },
  });

  return (
    <HasQueueDetailsContext.Provider value={true}>
      <QueueDetailsContext.Provider value={data}>
        {children}
      </QueueDetailsContext.Provider>
    </HasQueueDetailsContext.Provider>
  );
}

export function EpisodeQueueDetailsProvider({
  contentIds,
  children,
}: PropsWithChildren<EpisodeDetails>) {
  const hasQueueDetails = useContext(HasQueueDetailsContext);

  if (hasQueueDetails) {
    return <>{children}</>;
  }

  return (
    <QueueDetailsProvider contentIds={contentIds}>
      {children}
    </QueueDetailsProvider>
  );
}

export function useIsQueueDetailsLoaded() {
  return useContext(QueueDetailsContext) !== undefined;
}

export function useQueueItemForEpisode(episodeId: number) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    return queue?.find((item) => item.contentIds?.includes(episodeId));
  }, [episodeId, queue]);
}

export function useIsDownloadingEpisodes(episodeIds: number[]) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    if (!queue) {
      return false;
    }

    return queue.some((item) =>
      item.contentIds?.some((e) => episodeIds.includes(e))
    );
  }, [episodeIds, queue]);
}

export interface SeriesQueueDetails {
  count: number;
  episodesWithFiles: number;
}

export function useQueueDetailsForSeries(
  seriesId: number,
  seasonNumber?: number
) {
  const queue = useContext(QueueDetailsContext);

  return useMemo<SeriesQueueDetails>(() => {
    if (!queue) {
      return { count: 0, episodesWithFiles: 0 };
    }

    return queue.reduce<SeriesQueueDetails>(
      (acc: SeriesQueueDetails, item) => {
        if (
          item.trackedDownloadState === 'imported' ||
          item.gameId !== seriesId
        ) {
          return acc;
        }

        if (seasonNumber != null) {
          const season = item.ports?.find((s) => s.platformId === seasonNumber);

          acc.count += season?.contentCount ?? 0;
          acc.episodesWithFiles += season?.contentsWithFilesCount ?? 0;

          return acc;
        }

        acc.count += item.contentIds.length;
        acc.episodesWithFiles += item.contentsWithFilesCount;

        return acc;
      },
      {
        count: 0,
        episodesWithFiles: 0,
      }
    );
  }, [seriesId, seasonNumber, queue]);
}

export const useQueueDetails = () => {
  return useContext(QueueDetailsContext) ?? [];
};
