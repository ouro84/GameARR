import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';

export interface OrganizePreviewModel extends ModelBase {
  gameId: number;
  platformId: number;
  contentNumbers: number[];
  contentFileId: number;
  existingPath: string;
  newPath: string;
}

const DEFAULT_ORGANIZE_PREVIEW: OrganizePreviewModel[] = [];

const useOrganizePreview = (seriesId: number, seasonNumber?: number) => {
  const queryParams: { gameId: number; platformId?: number } = {
    gameId: seriesId,
  };

  if (seasonNumber != null) {
    queryParams.platformId = seasonNumber;
  }

  const { data, ...result } = useApiQuery<OrganizePreviewModel[]>({
    path: '/rename',
    queryParams,
  });

  return {
    items: data ?? DEFAULT_ORGANIZE_PREVIEW,
    ...result,
  };
};

export default useOrganizePreview;
