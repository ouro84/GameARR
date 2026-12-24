import React, { useCallback, useEffect, useState } from 'react';
import GameMonitoringOptionsPopoverContent from 'AddGame/GameMonitoringOptionsPopoverContent';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Popover from 'Components/Tooltip/Popover';
import { useUpdateGameMonitor } from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './MonitoringOptionsModalContent.module.css';

const NO_CHANGE = 'noChange';

export interface MonitoringOptionsModalContentProps {
  gameId: number;
  onModalClose: () => void;
}

function MonitoringOptionsModalContent({
  gameId,
  onModalClose,
}: MonitoringOptionsModalContentProps) {
  const { updateGameMonitor, isUpdatingGameMonitor, updateGameMonitorError } =
    useUpdateGameMonitor(true);

  const [monitor, setMonitor] = useState(NO_CHANGE);
  const wasSaving = usePrevious(isUpdatingGameMonitor);

  const handleMonitorChange = useCallback(({ value }: InputChanged<string>) => {
    setMonitor(value);
  }, []);

  const handleSavePress = useCallback(() => {
    if (monitor === NO_CHANGE) {
      return;
    }

    updateGameMonitor({
      games: [
        {
          id: gameId,
        },
      ],
      monitoringOptions: { monitor },
    });
  }, [monitor, gameId, updateGameMonitor]);

  useEffect(() => {
    if (!isUpdatingGameMonitor && wasSaving && !updateGameMonitorError) {
      onModalClose();
    }
  }, [isUpdatingGameMonitor, wasSaving, updateGameMonitorError, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('MonitorContents')}</ModalHeader>

      <ModalBody>
        <Alert className={styles.info} kind={kinds.INFO}>
          {translate('MonitorContentsModalInfo')}
        </Alert>

        <Form>
          <FormRow>
            <FormLabel>
              {translate('Monitoring')}

              <Popover
                anchor={<Icon className={styles.labelIcon} name={icons.INFO} />}
                title={translate('MonitoringOptions')}
                body={<GameMonitoringOptionsPopoverContent />}
                position={tooltipPositions.RIGHT}
              />
            </FormLabel>

            <FormInput
              type="monitorEpisodesSelect"
              name="monitor"
              value={monitor}
              includeNoChange={true}
              onChange={handleMonitorChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerButton
          isSpinning={isUpdatingGameMonitor}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerButton>
      </ModalFooter>
    </ModalContent>
  );
}

export default MonitoringOptionsModalContent;
