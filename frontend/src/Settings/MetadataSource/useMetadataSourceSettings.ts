import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { useManageSettings } from 'Settings/useSettings';

interface IgdbKeys {
  igdbClientId: string;
  igdbClientSecret: string;
}

export interface MetadataSourceSettingsModel extends IgdbKeys {
  igdbClientIdFromEnvironment: boolean;
  igdbClientSecretFromEnvironment: boolean;
}

const PATH = '/settings/metadata';

export const useManageMetadataSourceSettings = (onSaved?: () => void) => {
  const queryClient = useQueryClient();

  const {
    mutate: test,
    isPending: isTesting,
    error: testError,
    reset: resetTest,
  } = useApiMutation<void, IgdbKeys>({
    path: `${PATH}/test`,
    method: 'POST',
  });

  const handleSaved = useCallback(() => {
    // A search that failed without the right keys can now succeed
    queryClient.invalidateQueries({ queryKey: ['/game/lookup'] });
    onSaved?.();
  }, [queryClient, onSaved]);

  const { settings, saveSettings, ...otherSettings } =
    useManageSettings<MetadataSourceSettingsModel>(PATH, {
      testError,
      onSaved: handleSaved,
    });

  const saveKeys = useCallback(() => {
    resetTest();
    saveSettings();
  }, [resetTest, saveSettings]);

  const testKeys = useCallback(() => {
    test({
      igdbClientId: settings.igdbClientId.value,
      igdbClientSecret: settings.igdbClientSecret.value,
    });
  }, [settings, test]);

  return {
    ...otherSettings,
    settings,
    saveSettings: saveKeys,
    testKeys,
    isTesting,
    testError,
  };
};
