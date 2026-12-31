import React, { useCallback, useEffect, useMemo } from 'react';
import GameMonitorNewItemsOptionsPopoverContent from 'AddGame/GameMonitorNewItemsOptionsPopoverContent';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import PendingChangesModal from 'Components/Modal/PendingChangesModal';
import Popover from 'Components/Tooltip/Popover';
import Game from 'Game/Game';
import { useGame, useSaveGame } from 'Game/useGames';
import useModalCloseGuard from 'Helpers/Hooks/useModalCloseGuard';
import { usePendingChangesStore } from 'Helpers/Hooks/usePendingChangesStore';
import usePrevious from 'Helpers/Hooks/usePrevious';
import useUnsavedChanges from 'Helpers/Hooks/useUnsavedChanges';
import {
  icons,
  inputTypes,
  kinds,
  sizes,
  tooltipPositions,
} from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import selectSettings from 'Utilities/selectSettings';
import translate from 'Utilities/String/translate';
import styles from './EditGameModalContent.module.css';

export interface EditGameModalContentProps {
  gameId: number;
  onModalClose: () => void;
  onDeleteGamePress: () => void;
}

function EditGameModalContent({
  gameId,
  onModalClose,
  onDeleteGamePress,
}: EditGameModalContentProps) {
  const game = useGame(gameId)!;

  const { title, monitored, monitorNewItems, tags } = game;

  const { pendingChanges, setPendingChange, hasPendingChanges } =
    usePendingChangesStore<Game>({}, game);
  const { onClose, pendingChangesModalProps } = useUnsavedChanges({
    hasUnsavedChanges: hasPendingChanges,
    onDiscard: onModalClose,
  });

  useModalCloseGuard(onClose);

  const { saveGame, isSaving, saveError } = useSaveGame();
  const wasSaving = usePrevious(isSaving);

  const { settings, ...otherSettings } = useMemo(() => {
    return selectSettings(
      {
        monitored,
        monitorNewItems,
        tags,
      },
      pendingChanges,
      saveError
    );
  }, [monitored, monitorNewItems, tags, pendingChanges, saveError]);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      // @ts-expect-error name needs to be keyof Game
      setPendingChange(name, value);
    },
    [setPendingChange]
  );

  const handleSavePress = useCallback(() => {
    saveGame({
      ...game,
      ...pendingChanges,
    });
  }, [game, pendingChanges, saveGame]);

  useEffect(() => {
    if (!isSaving && wasSaving && !saveError) {
      onModalClose();
    }
  }, [isSaving, wasSaving, saveError, onModalClose]);

  return (
    <ModalContent onModalClose={onClose}>
      <ModalHeader>{translate('EditGameModalHeader', { title })}</ModalHeader>

      <ModalBody>
        <Form {...otherSettings}>
          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Monitored')}</FormLabel>

            <FormInputHelpText text={translate('MonitoredContentsHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="monitored"
              {...settings.monitored}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>
              {translate('MonitorNewPorts')}
              <Popover
                anchor={<Icon className={styles.labelIcon} name={icons.INFO} />}
                title={translate('MonitorNewPorts')}
                body={<GameMonitorNewItemsOptionsPopoverContent />}
                position={tooltipPositions.RIGHT}
              />
            </FormLabel>

            <FormInputHelpText text={translate('MonitorNewPortsHelpText')} />
            <FormInput
              type={inputTypes.MONITOR_NEW_ITEMS_SELECT}
              name="monitorNewItems"
              {...settings.monitorNewItems}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('Tags')}</FormLabel>

            <FormInput
              type={inputTypes.TAG}
              name="tags"
              {...settings.tags}
              onChange={handleInputChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
        <Button
          className={styles.deleteButton}
          kind={kinds.DANGER}
          onPress={onDeleteGamePress}
        >
          {translate('Delete')}
        </Button>

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerErrorButton
          error={saveError}
          isSpinning={isSaving}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerErrorButton>
      </ModalFooter>

      <PendingChangesModal {...pendingChangesModalProps} />
    </ModalContent>
  );
}

export default EditGameModalContent;
