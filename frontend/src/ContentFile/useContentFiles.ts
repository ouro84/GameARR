import { useQueryClient } from '@tanstack/react-query';
import { ContentEntity, getQueryKey } from 'Content/useContent';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import { ContentFile } from './ContentFile';

const DEFAULT_CONTENT_FILES: ContentFile[] = [];

interface GameContentFiles {
  gameId: number;
}

interface ContentFileIds {
  contentFileIds: number[];
}

export type ContentFileFilter = GameContentFiles | ContentFileIds;

const useContentFiles = (params: ContentFileFilter) => {
  const result = useApiQuery<ContentFile[]>({
    path: '/contentFile',
    queryParams: { ...params },
    queryOptions: {
      enabled:
        ('gameId' in params && params.gameId !== undefined) ||
        ('contentFileIds' in params && params.contentFileIds?.length > 0),
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_CONTENT_FILES,
    hasContentFiles: !!result.data?.length,
  };
};

export default useContentFiles;

export const useDeleteContentFile = (
  id: number,
  contentEntity: ContentEntity
) => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, void>({
    path: `/contentFile/${id}`,
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/contentFile'] });

        const contentQueryKey = getQueryKey(contentEntity);

        // Without a key every query in the cache would be invalidated
        if (contentQueryKey) {
          queryClient.invalidateQueries({ queryKey: contentQueryKey });
        }
      },
    },
  });

  return {
    deleteContentFile: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useDeleteContentFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending } = useApiMutation<unknown, ContentFileIds>({
    path: '/contentFile/bulk',
    method: 'DELETE',
    mutationOptions: {
      // Some files may be gone even when others were refused
      onSettled: () => {
        queryClient.invalidateQueries({ queryKey: ['/contentFile'] });
        queryClient.invalidateQueries({ queryKey: ['/manualimport'] });
        queryClient.invalidateQueries({ queryKey: ['/content'] });
      },
    },
  });

  return {
    deleteContentFiles: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useUnlinkContentFiles = (contentEntity: ContentEntity) => {
  const queryClient = useQueryClient();

  const { mutate, error, isPending, reset } = useApiMutation<
    unknown,
    ContentFileIds
  >({
    path: '/contentFile/unlink',
    method: 'POST',
    mutationOptions: {
      // Some files may be unlinked even when others were refused
      onSettled: () => {
        queryClient.invalidateQueries({ queryKey: ['/contentFile'] });
        queryClient.invalidateQueries({ queryKey: ['/manualimport'] });
        queryClient.invalidateQueries({ queryKey: ['/content'] });
        queryClient.invalidateQueries({ queryKey: ['/game'] });
        queryClient.invalidateQueries({ queryKey: ['/libraryimport'] });

        const contentQueryKey = getQueryKey(contentEntity);

        // Without a key every query in the cache would be invalidated
        if (contentQueryKey) {
          queryClient.invalidateQueries({ queryKey: contentQueryKey });
        }
      },
    },
  });

  return {
    unlinkContentFiles: mutate,
    isUnlinking: isPending,
    unlinkError: error,
    resetUnlinkError: reset,
  };
};

export const useUpdateContentFiles = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    unknown,
    Partial<ContentFile>[]
  >({
    path: '/contentFile/bulk',
    method: 'PUT',
    mutationOptions: {
      onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['/contentFile'] });
      },
    },
  });

  return {
    updateContentFiles: mutate,
    isUpdating: isPending,
    updateError: error,
  };
};
