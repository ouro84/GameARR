import React, { useCallback, useState } from 'react';
import SettingsCard from 'Components/SettingsCard/SettingsCard';
import SettingsCardStatus from 'Components/SettingsCard/SettingsCardStatus';
import { Platform } from 'Platform/usePlatforms';
import translate from 'Utilities/String/translate';
import EditPreferenceProfileModal from './EditPreferenceProfileModal';
import {
  getAllowedSummary,
  getFormatLabel,
  getLanguageLabel,
  getRegionLabel,
} from './preferenceLabels';
import styles from './PreferenceProfile.module.css';

interface PreferenceProfileProps {
  platform: Platform;
}

function PreferenceProfile({ platform }: PreferenceProfileProps) {
  const { id, name, preferenceProfile } = platform;
  const { languages, regions, formats, upgradeAllowed } = preferenceProfile;

  const [isEditModalOpen, setIsEditModalOpen] = useState(false);

  const handleEditPress = useCallback(() => {
    setIsEditModalOpen(true);
  }, []);

  const handleEditModalClose = useCallback(() => {
    setIsEditModalOpen(false);
  }, []);

  return (
    <SettingsCard
      name={name}
      aria-label={translate('EditPreferenceProfileName', { name })}
      onPress={handleEditPress}
    >
      <SettingsCardStatus
        dot={upgradeAllowed ? 'active' : undefined}
        segments={[translate(upgradeAllowed ? 'UpgradesOn' : 'UpgradesOff')]}
      />

      <dl className={styles.criteria}>
        <dt className={styles.criterion}>{translate('Languages')}</dt>
        <dd className={styles.values}>
          {getAllowedSummary(languages, getLanguageLabel)}
        </dd>

        <dt className={styles.criterion}>{translate('Regions')}</dt>
        <dd className={styles.values}>
          {getAllowedSummary(regions, getRegionLabel)}
        </dd>

        {formats.length ? (
          <>
            <dt className={styles.criterion}>{translate('Formats')}</dt>
            <dd className={styles.values}>
              {getAllowedSummary(formats, getFormatLabel)}
            </dd>
          </>
        ) : null}
      </dl>

      <EditPreferenceProfileModal
        id={id}
        isOpen={isEditModalOpen}
        onModalClose={handleEditModalClose}
      />
    </SettingsCard>
  );
}

export default PreferenceProfile;
