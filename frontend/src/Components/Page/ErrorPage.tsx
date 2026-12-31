import React from 'react';
import { ApiError } from 'Utilities/Fetch/fetchJson';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import styles from './ErrorPage.module.css';

interface ErrorPageProps {
  version: string;
  isLocalStorageSupported: boolean;
  translationsError: ApiError | null;
  gamesError: ApiError | null;
  customFiltersError: ApiError | null;
  tagsError: ApiError | null;
  uiSettingsError: ApiError | null;
  systemStatusError: ApiError | null;
  platformsError: ApiError | null;
}

function ErrorPage(props: ErrorPageProps) {
  const {
    version,
    isLocalStorageSupported,
    translationsError,
    gamesError,
    customFiltersError,
    tagsError,
    uiSettingsError,
    systemStatusError,
    platformsError,
  } = props;

  let errorMessage = translate('FailedToLoadSonarr');

  if (!isLocalStorageSupported) {
    errorMessage = translate('LocalStorageIsNotSupported');
  } else if (translationsError) {
    errorMessage = getErrorMessage(
      translationsError,
      translate('FailedToLoadTranslationsFromApi')
    );
  } else if (gamesError) {
    errorMessage = getErrorMessage(
      gamesError,
      translate('FailedToLoadGamesFromApi')
    );
  } else if (customFiltersError) {
    errorMessage = getErrorMessage(
      customFiltersError,
      translate('FailedToLoadCustomFiltersFromApi')
    );
  } else if (tagsError) {
    errorMessage = getErrorMessage(
      tagsError,
      translate('FailedToLoadTagsFromApi')
    );
  } else if (uiSettingsError) {
    errorMessage = getErrorMessage(
      uiSettingsError,
      translate('FailedToLoadUiSettingsFromApi')
    );
  } else if (systemStatusError) {
    errorMessage = getErrorMessage(
      systemStatusError,
      translate('FailedToLoadSystemStatusFromApi')
    );
  } else if (platformsError) {
    errorMessage = getErrorMessage(
      platformsError,
      translate('FailedToLoadPlatformsFromApi')
    );
  }

  return (
    <div className={styles.page}>
      <div>{errorMessage}</div>

      <div className={styles.version}>
        {translate('VersionNumber', { version })}
      </div>
    </div>
  );
}

export default ErrorPage;
