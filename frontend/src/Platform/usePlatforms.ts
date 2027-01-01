import { useMutation, useQueryClient } from '@tanstack/react-query';
import ModelBase from 'App/ModelBase';
import {
  addOrUpdateQueryClientItem,
  getValidationFailures,
} from 'Helpers/Hooks/useApiMutation';
import { QueryOptions } from 'Helpers/Hooks/useApiQuery';
import Language from 'Language/Language';
import Region from 'Region/Region';
import {
  useManageProviderSettings,
  useProviderSettings,
} from 'Settings/useProviderSettings';
import fetchJson, { ApiError } from 'Utilities/Fetch/fetchJson';
import getQueryPath from 'Utilities/Fetch/getQueryPath';
import getErrorMessage from 'Utilities/Object/getErrorMessage';

export interface PreferenceItem {
  allowed: boolean;
}

export interface PreferredLanguage extends PreferenceItem {
  language: Language;
}

export interface PreferredRegion extends PreferenceItem {
  region: Region;
}

export interface PreferredFormat extends PreferenceItem {
  format: string;
}

export interface CustomFormatItem {
  format: number;
  name: string;
  score: number;
}

// The lists run from the most to the least wanted value
export interface PreferenceProfile {
  languages: PreferredLanguage[];
  regions: PreferredRegion[];
  formats: PreferredFormat[];
  preferVerifiedDump: boolean;
  upgradeAllowed: boolean;
  minCustomFormatScore: number;
  customFormatItems: CustomFormatItem[];
}

export interface Platform extends ModelBase {
  key: string;
  name: string;
  path?: string;
  esDeFolder?: string;
  preferenceProfile: PreferenceProfile;
}

interface CopyPreferenceProfilePayload {
  source: Platform;
  isSourceChanged: boolean;
  targets: Platform[];
}

export interface CopyFailure {
  platform: Platform;
  messages: string[];
}

const PATH = '/platform';
const SENT_ONLY_IF_CHANGED: (keyof Platform)[] = ['path'];

export const usePlatforms = (
  queryOptions?: QueryOptions<Platform[]>['queryOptions']
) => {
  return useProviderSettings<Platform>({ path: PATH, queryOptions });
};

export const useManagePlatform = (id: number) => {
  return useManageProviderSettings<Platform>(
    id,
    {} as Platform,
    PATH,
    SENT_ONLY_IF_CHANGED
  );
};

export const getErrorMessages = (error: ApiError) => {
  const { errors } = getValidationFailures(error);

  return errors.length
    ? errors.map(({ errorMessage }) => errorMessage)
    : [getErrorMessage(error) || error.message];
};

// Copies the Preference Profile of a platform to others, except the formats, which belong to each platform.
// The folder of the source is only saved when the source gives it, the ones of the targets never are.
// Fails when the source cannot be saved. Otherwise returns the platforms that could not be updated.
export const useCopyPreferenceProfile = () => {
  const queryClient = useQueryClient();

  const savePlatform = async (platform: Platform) => {
    const updatedPlatform = await fetchJson<Platform, Platform>({
      path: getQueryPath(`${PATH}/${platform.id}`),
      method: 'PUT',
      headers: {
        'X-Api-Key': window.GameARR.apiKey,
        'X-GameARR-Client': 'GameARR',
      },
      body: platform,
    });

    queryClient.setQueryData<Platform[]>([PATH], (platforms = []) =>
      addOrUpdateQueryClientItem(platforms, updatedPlatform, 'id')
    );
  };

  return useMutation<CopyFailure[], ApiError, CopyPreferenceProfilePayload>({
    mutationFn: async ({ source, isSourceChanged, targets }) => {
      const failures: CopyFailure[] = [];

      if (isSourceChanged) {
        await savePlatform(source);
      }

      for (const platform of targets) {
        try {
          await savePlatform({
            ...platform,
            path: undefined,
            preferenceProfile: {
              ...source.preferenceProfile,
              formats: platform.preferenceProfile.formats,
            },
          });
        } catch (error) {
          failures.push({
            platform,
            messages: getErrorMessages(error as ApiError),
          });
        }
      }

      return failures;
    },
  });
};
