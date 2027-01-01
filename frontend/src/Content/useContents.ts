import { keepPreviousData } from '@tanstack/react-query';
import { useEffect } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Content from './Content';
import { setContentQueryKey } from './useContent';

const DEFAULT_CONTENTS: Content[] = [];

interface GameContents {
  gameId: number;
}

interface PortContents {
  gameId: number | undefined;
  platformId: number | undefined;
  isSelection: boolean;
}

interface ContentIds {
  contentIds: number[];
}

interface ContentFileId {
  contentFileId: number;
}

export type ContentFilter =
  | GameContents
  | PortContents
  | ContentIds
  | ContentFileId;

interface UseContentsOptions {
  keepPreviousData?: boolean;
}

const useContents = (
  params: ContentFilter,
  options: UseContentsOptions = {}
) => {
  const setQueryKey = !('isSelection' in params);

  const { isPlaceholderData, queryKey, ...result } = useApiQuery<Content[]>({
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
      setContentQueryKey('contents', queryKey);
    }
  }, [setQueryKey, isPlaceholderData, queryKey]);

  return {
    ...result,
    isPlaceholderData,
    queryKey,
    data: result.data ?? DEFAULT_CONTENTS,
  };
};

export default useContents;
