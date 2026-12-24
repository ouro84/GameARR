import React, { useCallback, useMemo } from 'react';
import {
  AddGameOptions,
  setAddGameOption,
  useAddGameLanguage,
  useAddGameOptions,
} from 'AddGame/addGameOptionsStore';
import EnhancedSelectInput, {
  EnhancedSelectInputValue,
} from 'Components/Form/Select/EnhancedSelectInput';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorEpisodesSelectInput from 'Components/Form/Select/MonitorEpisodesSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Button from 'Components/Link/Button';
import { kinds } from 'Helpers/Props';
import Language from 'Language/Language';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './ImportGameDefaults.module.css';

interface ImportGameDefaultsProps {
  isApplyDisabled: boolean;
  onApplyDefaults: () => void;
}

function ImportGameDefaults({
  isApplyDisabled,
  onApplyDefaults,
}: ImportGameDefaultsProps) {
  const { monitor, qualityProfileId, seasonFolder } = useAddGameOptions();
  const language = useAddGameLanguage();

  const portFolderOptions: EnhancedSelectInputValue<boolean>[] = useMemo(
    () => [
      { key: true, value: translate('Yes') },
      { key: false, value: translate('No') },
    ],
    []
  );

  const handleInputChange = useCallback(
    ({
      name,
      value,
    }: InputChanged<string | number | boolean | number[] | Language>) => {
      setAddGameOption(name as keyof AddGameOptions, value);
    },
    []
  );

  return (
    <div className={styles.defaultsBar}>
      <div className={styles.defaultsContent}>
        <div className={styles.defaultsIdentity}>
          <div className={styles.defaultsTitle}>{translate('Defaults')}</div>
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('Monitor')}</div>
          <MonitorEpisodesSelectInput
            name="monitor"
            value={monitor}
            modalTitle={translate('Monitor')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('QualityProfile')}
          </div>
          <QualityProfileSelectInput
            name="qualityProfileId"
            value={qualityProfileId}
            modalTitle={translate('QualityProfile')}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>
            {translate('MetadataLanguage')}
          </div>
          <LanguageSelectInput
            name="language"
            value={language}
            modalTitle={translate('MetadataLanguage')}
            includeAny={false}
            onChange={handleInputChange}
          />
        </div>

        <div className={styles.setting}>
          <div className={styles.settingLabel}>{translate('SeasonFolder')}</div>
          <EnhancedSelectInput
            name="seasonFolder"
            value={seasonFolder}
            modalTitle={translate('SeasonFolder')}
            values={portFolderOptions}
            onChange={handleInputChange}
          />
        </div>

        <Button
          className={styles.applyButton}
          kind={kinds.DEFAULT}
          isDisabled={isApplyDisabled}
          onPress={onApplyDefaults}
        >
          {translate('ApplyToSelected')}
        </Button>
      </div>
    </div>
  );
}

export default ImportGameDefaults;
