import React, { useCallback } from 'react';
import {
  AddGameOptions,
  setAddGameOption,
  useAddGameOptions,
} from 'AddGame/addGameOptionsStore';
import MonitorContentsSelectInput from 'Components/Form/Select/MonitorContentsSelectInput';
import Button from 'Components/Link/Button';
import { kinds } from 'Helpers/Props';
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
  const { monitor } = useAddGameOptions();

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged<string | boolean | number[]>) => {
      setAddGameOption(
        name as keyof AddGameOptions,
        value as AddGameOptions[keyof AddGameOptions]
      );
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
          <MonitorContentsSelectInput
            name="monitor"
            value={monitor}
            modalTitle={translate('Monitor')}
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
