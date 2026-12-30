import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Queue from 'typings/Queue';

interface ContentDetails {
  contentIds: number[];
}

interface GameDetails {
  gameId: number;
}

interface AllDetails {
  all: boolean;
}

type QueueDetailsFilter = AllDetails | ContentDetails | GameDetails;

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

export function ContentQueueDetailsProvider({
  contentIds,
  children,
}: PropsWithChildren<ContentDetails>) {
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

export function useQueueItemForContent(contentId: number) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    return queue?.find((item) => item.contentIds?.includes(contentId));
  }, [contentId, queue]);
}

export function useIsDownloadingContents(contentIds: number[]) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    if (!queue) {
      return false;
    }

    return queue.some((item) =>
      item.contentIds?.some((e) => contentIds.includes(e))
    );
  }, [contentIds, queue]);
}

export interface GameQueueDetails {
  count: number;
  contentsWithFiles: number;
}

export function useQueueDetailsForGame(gameId: number, platformId?: number) {
  const queue = useContext(QueueDetailsContext);

  return useMemo<GameQueueDetails>(() => {
    if (!queue) {
      return { count: 0, contentsWithFiles: 0 };
    }

    return queue.reduce<GameQueueDetails>(
      (acc: GameQueueDetails, item) => {
        if (
          item.trackedDownloadState === 'imported' ||
          item.gameId !== gameId
        ) {
          return acc;
        }

        if (platformId != null) {
          const port = item.ports?.find((s) => s.platformId === platformId);

          acc.count += port?.contentCount ?? 0;
          acc.contentsWithFiles += port?.contentsWithFilesCount ?? 0;

          return acc;
        }

        acc.count += item.contentIds.length;
        acc.contentsWithFiles += item.contentsWithFilesCount;

        return acc;
      },
      {
        count: 0,
        contentsWithFiles: 0,
      }
    );
  }, [gameId, platformId, queue]);
}

export const useQueueDetails = () => {
  return useContext(QueueDetailsContext) ?? [];
};
