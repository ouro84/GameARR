import { useMemo } from 'react';
import { useTranslations } from 'App/useTranslations';
import useCommands from 'Commands/useCommands';
import useCustomFilters from 'Filters/useCustomFilters';
import useGames from 'Game/useGames';
import useInitializeLanguage from 'Language/useInitializeLanguage';
import { useLanguages } from 'Language/useLanguages';
import { usePlatforms } from 'Platform/usePlatforms';
import useIndexerFlags from 'Settings/Indexers/useIndexerFlags';
import { useUiSettings } from 'Settings/UI/useUiSettings';
import useSystemStatus from 'System/Status/useSystemStatus';
import useTags from 'Tags/useTags';

const useAppPage = () => {
  useCommands();

  const { isInitialized: isLanguageInitialized } = useInitializeLanguage();

  const { isFetched: isCustomFiltersFetched, error: customFiltersError } =
    useCustomFilters();

  const { isFetched: isGamesFetched, error: gamesError } = useGames();

  const { isFetched: isSystemStatusFetched, error: systemStatusError } =
    useSystemStatus();

  const { isFetched: isTagsFetched, error: tagsError } = useTags();

  const { isFetched: isTranslationsFetched, error: translationsError } =
    useTranslations();

  const { isFetched: isUiSettingsFetched, error: uiSettingsError } =
    useUiSettings();

  const { isFetched: isLanguagesFetched, error: languagesError } =
    useLanguages();

  const { isFetched: isIndexerFlagsFetched, error: indexerFlagsError } =
    useIndexerFlags();

  const { isFetched: isPlatformsFetched, error: platformsError } =
    usePlatforms();

  const isPopulated =
    isCustomFiltersFetched &&
    isIndexerFlagsFetched &&
    isLanguageInitialized &&
    isGamesFetched &&
    isSystemStatusFetched &&
    isTagsFetched &&
    isTranslationsFetched &&
    isUiSettingsFetched &&
    isLanguagesFetched &&
    isPlatformsFetched;

  const { hasError, errors } = useMemo(() => {
    return {
      hasError: !!(
        customFiltersError ||
        gamesError ||
        uiSettingsError ||
        languagesError ||
        indexerFlagsError ||
        platformsError ||
        systemStatusError ||
        tagsError ||
        translationsError
      ),
      errors: {
        gamesError,
        customFiltersError,
        tagsError,
        uiSettingsError,
        languagesError,
        indexerFlagsError,
        platformsError,
        systemStatusError,
        translationsError,
      },
    };
  }, [
    customFiltersError,
    gamesError,
    uiSettingsError,
    languagesError,
    indexerFlagsError,
    platformsError,
    systemStatusError,
    tagsError,
    translationsError,
  ]);

  const isLocalStorageSupported = useMemo(() => {
    const key = 'gamearrTest';

    try {
      localStorage.setItem(key, key);
      localStorage.removeItem(key);

      return true;
    } catch {
      return false;
    }
  }, []);

  return useMemo(() => {
    return { errors, hasError, isLocalStorageSupported, isPopulated };
  }, [errors, hasError, isLocalStorageSupported, isPopulated]);
};

export default useAppPage;
