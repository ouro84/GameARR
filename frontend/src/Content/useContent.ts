import { QueryKey, useQueryClient } from '@tanstack/react-query';
import { create } from 'zustand';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { PagedQueryResponse } from 'Helpers/Hooks/usePagedApiQuery';
import { CalendarItem } from 'typings/Calendar';
import Content from './Content';

export type ContentEntity =
  | 'calendar'
  | 'episodes'
  | 'interactiveImport.episodes'
  | 'wanted.cutoffUnmet'
  | 'wanted.missing';

interface ContentQueryKeyStore {
  calendar: QueryKey | null;
  contents: QueryKey | null;
  cutoffUnmet: QueryKey | null;
  missing: QueryKey | null;
}

const contentQueryKeyStore = create<ContentQueryKeyStore>(() => ({
  calendar: null,
  contents: null,
  cutoffUnmet: null,
  missing: null,
}));

export const getQueryKey = (contentEntity: ContentEntity) => {
  switch (contentEntity) {
    case 'calendar':
      return contentQueryKeyStore.getState().calendar;
    case 'episodes':
      return contentQueryKeyStore.getState().contents;
    case 'wanted.cutoffUnmet':
      return contentQueryKeyStore.getState().cutoffUnmet;
    case 'wanted.missing':
      return contentQueryKeyStore.getState().missing;
    default:
      return null;
  }
};

export const setContentQueryKey = (
  contentEntity: ContentEntity,
  queryKey: QueryKey | null
) => {
  switch (contentEntity) {
    case 'calendar':
      contentQueryKeyStore.setState({ calendar: queryKey });
      break;
    case 'episodes':
      contentQueryKeyStore.setState({ contents: queryKey });
      break;
    case 'wanted.cutoffUnmet':
      contentQueryKeyStore.setState({ cutoffUnmet: queryKey });
      break;
    case 'wanted.missing':
      contentQueryKeyStore.setState({ missing: queryKey });
      break;
    default:
      break;
  }
};

const useContent = (
  contentId: number | undefined,
  contentEntity: ContentEntity
) => {
  const queryClient = useQueryClient();
  const queryKey = getQueryKey(contentEntity);

  if (contentEntity === 'calendar') {
    return queryKey
      ? queryClient
          .getQueryData<CalendarItem[]>(queryKey)
          ?.find((e) => e.id === contentId)
      : undefined;
  }

  if (contentEntity === 'episodes') {
    return queryKey
      ? queryClient
          .getQueryData<Content[]>(queryKey)
          ?.find((e) => e.id === contentId)
      : undefined;
  }

  if (
    contentEntity === 'wanted.cutoffUnmet' ||
    contentEntity === 'wanted.missing'
  ) {
    return queryKey
      ? queryClient
          .getQueryData<PagedQueryResponse<Content>>(queryKey)
          ?.records?.find((e) => e.id === contentId)
      : undefined;
  }

  return undefined;
};

export default useContent;

interface ToggleContentsMonitored {
  contentIds: number[];
  monitored: boolean;
}

export const useToggleContentsMonitored = (queryKey: QueryKey) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, variables } = useApiMutation<
    unknown,
    ToggleContentsMonitored
  >({
    path: '/content/monitor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (_data, variables) => {
        queryClient.setQueryData<
          Content[] | PagedQueryResponse<Content> | undefined
        >(queryKey, (oldData) => {
          if (!oldData) {
            return oldData;
          }

          if ('records' in oldData) {
            return {
              ...oldData,
              records: oldData.records.map((record) => {
                if (variables.contentIds.includes(record.id)) {
                  return {
                    ...record,
                    monitored: variables.monitored,
                  };
                }

                return record;
              }),
            };
          }

          return oldData.map((oldContent) => {
            if (variables.contentIds.includes(oldContent.id)) {
              return {
                ...oldContent,
                monitored: variables.monitored,
              };
            }

            return oldContent;
          });
        });

        queryClient.invalidateQueries({ queryKey });
      },
    },
  });

  return {
    toggleContentsMonitored: mutate,
    isToggling: isPending,
    togglingContentIds: variables?.contentIds ?? [],
    togglingMonitored: variables?.monitored,
  };
};

const DEFAULT_CONTENTS: Content[] = [];

export const useContentsWithIds = (contentIds: number[]) => {
  const queryClient = useQueryClient();
  const queryKey = contentQueryKeyStore((state) => state.contents);

  return queryKey
    ? queryClient
        .getQueryData<Content[]>(queryKey)
        ?.filter((e) => contentIds.includes(e.id)) ?? DEFAULT_CONTENTS
    : DEFAULT_CONTENTS;
};
