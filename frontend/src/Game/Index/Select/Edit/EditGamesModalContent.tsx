import React, { useCallback, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './EditGamesModalContent.module.css';

interface SavePayload {
  monitored?: boolean;
  monitorNewItems?: string;
}

export interface EditGamesModalContentProps {
  onSavePress(payload: object): void;
  onModalClose(): void;
}

const NO_CHANGE = 'noChange';

const monitoredOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: NO_CHANGE,
    get value() {
      return translate('NoChange');
    },
    isDisabled: true,
  },
  {
    key: 'monitored',
    get value() {
      return translate('Monitored');
    },
  },
  {
    key: 'unmonitored',
    get value() {
      return translate('Unmonitored');
    },
  },
];

function EditGamesModalContent(props: EditGamesModalContentProps) {
  const { onSavePress, onModalClose } = props;

  const [monitored, setMonitored] = useState(NO_CHANGE);
  const [monitorNewItems, setMonitorNewItems] = useState(NO_CHANGE);
  const { selectedCount } = useSelect();

  const handleSavePress = useCallback(() => {
    let hasChanges = false;
    const payload: SavePayload = {};

    if (monitored !== NO_CHANGE) {
      hasChanges = true;
      payload.monitored = monitored === 'monitored';
    }

    if (monitorNewItems !== NO_CHANGE) {
      hasChanges = true;
      payload.monitorNewItems = monitorNewItems;
    }

    if (hasChanges) {
      onSavePress(payload);
    }

    onModalClose();
  }, [monitored, monitorNewItems, onSavePress, onModalClose]);

  const onInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      switch (name) {
        case 'monitored':
          setMonitored(value as string);
          break;
        case 'monitorNewItems':
          setMonitorNewItems(value as string);
          break;
        default:
          console.warn('EditGamesModalContent Unknown Input');
      }
    },
    [setMonitored]
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('EditSelectedGames')}</ModalHeader>
      <ModalBody>
        <FormRow>
          <FormLabel>{translate('Monitored')}</FormLabel>

          <FormInput
            type={inputTypes.SELECT}
            name="monitored"
            value={monitored}
            values={monitoredOptions}
            onChange={onInputChange}
          />
        </FormRow>

        <FormRow>
          <FormLabel>{translate('MonitorNewItems')}</FormLabel>

          <FormInput
            type={inputTypes.MONITOR_NEW_ITEMS_SELECT}
            name="monitorNewItems"
            value={monitorNewItems}
            includeNoChange={true}
            includeNoChangeDisabled={false}
            onChange={onInputChange}
          />
        </FormRow>
      </ModalBody>
      <ModalFooter className={styles.modalFooter}>
        <div className={styles.selected}>
          {translate('CountGamesSelected', { count: selectedCount })}
        </div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button onPress={handleSavePress}>{translate('ApplyChanges')}</Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

export default EditGamesModalContent;
