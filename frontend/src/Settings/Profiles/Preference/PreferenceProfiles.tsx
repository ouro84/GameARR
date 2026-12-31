import React from 'react';
import PageSectionContent from 'Components/Page/PageSectionContent';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import { usePlatforms } from 'Platform/usePlatforms';
import translate from 'Utilities/String/translate';
import PreferenceProfile from './PreferenceProfile';

function PreferenceProfiles() {
  const { data, error, isFetching, isFetched } = usePlatforms();

  return (
    <PageSectionContent
      errorMessage={translate('PreferenceProfilesLoadError')}
      error={error}
      isFetching={isFetching}
      isPopulated={isFetched}
    >
      <div className={settingsCardStyles.grid}>
        {data.map((platform) => (
          <PreferenceProfile key={platform.id} platform={platform} />
        ))}
      </div>
    </PageSectionContent>
  );
}

export default PreferenceProfiles;
