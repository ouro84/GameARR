import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import GameDeleteList from '../GameDeleteList';
import useSelectedGamesStats from '../useSelectedGamesStats';
import styles from './DeleteGameFilesModalContent.module.css';

export interface DeleteGameFilesModalContentProps {
  onModalClose(): void;
}

function DeleteGameFilesModalContent({
  onModalClose,
}: DeleteGameFilesModalContentProps) {
  const { games, gameIds, totalContentFileCount, totalSizeOnDisk } =
    useSelectedGamesStats();
  const executeCommand = useExecuteCommand();

  const onDeleteGameConfirmed = useCallback(() => {
    executeCommand({
      name: CommandNames.DeleteGameFiles,
      gameIds,
    });

    onModalClose();
  }, [gameIds, executeCommand, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteSelectedGameFiles')}</ModalHeader>

      <ModalBody>
        <div className={styles.message}>
          {translate('DeleteGameFilesConfirmation', {
            count: games.length,
          })}
        </div>

        <GameDeleteList
          games={games}
          showFileDetails={true}
          totalContentFileCount={totalContentFileCount}
          totalSizeOnDisk={totalSizeOnDisk}
          styles={styles}
        />
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.DANGER} onPress={onDeleteGameConfirmed}>
          {translate('Delete')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default DeleteGameFilesModalContent;
