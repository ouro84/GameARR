import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import {
  setGameDeleteOptions,
  useGameDeleteOptions,
} from 'Game/gameOptionsStore';
import { inputTypes, kinds } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import GameDeleteList from './GameDeleteList';
import useSelectedGamesStats from './useSelectedGamesStats';
import styles from './DeleteGamesModalContent.module.css';

export interface DeleteGamePayload {
  deleteFiles: boolean;
  addImportListExclusion: boolean;
}

export interface DeleteGamesModalContentProps {
  onDeletePress(payload: DeleteGamePayload): void;
  onModalClose(): void;
}

function DeleteGamesModalContent({
  onDeletePress,
  onModalClose,
}: DeleteGamesModalContentProps) {
  const { addImportListExclusion } = useGameDeleteOptions();
  const [deleteFiles, setDeleteFiles] = useState(false);
  const { games, totalContentFileCount, totalSizeOnDisk } =
    useSelectedGamesStats();

  const onDeleteFilesChange = useCallback(
    ({ value }: InputChanged<boolean>) => {
      setDeleteFiles(value);
    },
    [setDeleteFiles]
  );

  const onDeleteOptionChange = useCallback(
    ({ name, value }: { name: string; value: boolean }) => {
      setGameDeleteOptions({
        [name]: value,
      });
    },
    []
  );

  const onDeleteGameConfirmed = useCallback(() => {
    setDeleteFiles(false);

    onDeletePress({
      deleteFiles,
      addImportListExclusion,
    });
  }, [deleteFiles, addImportListExclusion, setDeleteFiles, onDeletePress]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteSelectedGames')}</ModalHeader>
      <ModalBody>
        <div>
          <FormRow>
            <FormLabel>{translate('AddListExclusion')}</FormLabel>
            <FormInputHelpText
              text={translate('AddListExclusionGamesHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="addImportListExclusion"
              value={addImportListExclusion}
              onChange={onDeleteOptionChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>
              {games.length > 1
                ? translate('DeleteGameFolders')
                : translate('DeleteGameFolder')}
            </FormLabel>
            <FormInputHelpText
              text={
                games.length > 1
                  ? translate('DeleteGameFoldersHelpText')
                  : translate('DeleteGameFolderHelpText')
              }
            />
            <FormInput
              type={inputTypes.CHECK}
              name="deleteFiles"
              value={deleteFiles}
              kind="danger"
              onChange={onDeleteFilesChange}
            />
          </FormRow>
        </div>

        <div className={styles.message}>
          {deleteFiles
            ? translate('DeleteGameFolderCountWithFilesConfirmation', {
                count: games.length,
              })
            : translate('DeleteGameFolderCountConfirmation', {
                count: games.length,
              })}
        </div>

        <GameDeleteList
          games={games}
          showFileDetails={deleteFiles}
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

export default DeleteGamesModalContent;
