import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Quality from 'Quality/Quality';
import { useProviderSettings } from 'Settings/useProviderSettings';

export interface QualityProfileQualityItem {
  quality: Quality;
  allowed: boolean;
  minSize: number | null;
  maxSize: number | null;
  preferredSize: number | null;
}

export interface QualityProfileGroup {
  id: number;
  items: QualityProfileQualityItem[];
  allowed: boolean;
  name: string;
}

export type QualityProfileItems = (
  | QualityProfileQualityItem
  | QualityProfileGroup
)[];

export interface QualityProfileModel extends ModelBase {
  name: string;
  upgradeAllowed: boolean;
  cutoff: number;
  items: QualityProfileItems;
}

const PATH = '/qualityprofile';

export const useQualityProfile = (id: number | undefined) => {
  const { data } = useQualityProfiles();

  if (id === undefined) {
    return undefined;
  }

  return data.find((profile) => profile.id === id);
};

export const useQualityProfilesData = () => {
  const { data } = useQualityProfiles();

  return data;
};

export const useQualityProfiles = () => {
  return useProviderSettings<QualityProfileModel>({
    path: PATH,
    queryOptions: {
      staleTime: 30 * 1000,
    },
  });
};

export const useQualityProfileSchema = (enabled: boolean) => {
  const { isLoading, isFetched, error, data } =
    useApiQuery<QualityProfileModel>({
      path: `${PATH}/schema`,
      queryOptions: {
        enabled,
      },
    });

  return {
    isSchemaLoading: isLoading,
    isSchemaFetched: isFetched,
    schemaError: error,
    schema: data ?? ({} as QualityProfileModel),
  };
};
