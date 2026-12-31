import React, { useCallback, useState } from 'react';
import Alert from 'Components/Alert';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import useContentFiles from 'ContentFile/useContentFiles';
import {
  setGameDeleteOptions,
  useGameDeleteOptions,
} from 'Game/gameOptionsStore';
import { useDeleteGame, useGame } from 'Game/useGames';
import { icons, inputTypes, kinds } from 'Helpers/Props';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './DeleteGameModalContent.module.css';

export interface DeleteGameModalContentProps {
  gameId: number;
  onModalClose: () => void;
}

function DeleteGameModalContent({
  gameId,
  onModalClose,
}: DeleteGameModalContentProps) {
  const { title, path } = useGame(gameId)!;

  const { addImportListExclusion } = useGameDeleteOptions();
  const {
    data: contentFiles,
    hasContentFiles,
    isLoading,
    error,
  } = useContentFiles({ gameId });
  const [deleteFiles, setDeleteFiles] = useState(false);

  // Only what the window lists may leave the disk
  const { deleteGame } = useDeleteGame(gameId, {
    deleteFiles: deleteFiles && hasContentFiles,
    addImportListExclusion,
  });

  const handleDeleteFilesChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setDeleteFiles(value);
    },
    []
  );

  const handleDeleteGameConfirmed = useCallback(() => {
    deleteGame();

    onModalClose();
  }, [deleteGame, onModalClose]);

  const handleDeleteOptionChange = useCallback(
    ({ name, value }: CheckInputChanged) => {
      setGameDeleteOptions({ [name]: value });
    },
    []
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteGameModalHeader', { title })}</ModalHeader>

      <ModalBody>
        <div className={styles.pathContainer}>
          <Icon className={styles.pathIcon} name={icons.FOLDER} />

          {path}
        </div>

        <FormRow>
          <FormLabel>{translate('AddListExclusion')}</FormLabel>

          <FormInputHelpText
            text={translate('AddListExclusionSingleGameHelpText')}
          />
          <FormInput
            type={inputTypes.CHECK}
            name="addImportListExclusion"
            value={addImportListExclusion}
            onChange={handleDeleteOptionChange}
          />
        </FormRow>

        {isLoading ? <LoadingIndicator /> : null}

        {error ? (
          <Alert kind={kinds.DANGER}>
            {translate('ContentFilesLoadError')}
          </Alert>
        ) : null}

        {hasContentFiles ? (
          <FormRow>
            <FormLabel>
              {translate('DeleteContentFiles', {
                contentFileCount: contentFiles.length,
              })}
            </FormLabel>

            <FormInputHelpText text={translate('DeleteContentFilesHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="deleteFiles"
              value={deleteFiles}
              kind={kinds.DANGER}
              onChange={handleDeleteFilesChange}
            />
          </FormRow>
        ) : null}

        {deleteFiles && hasContentFiles ? (
          <div className={styles.deleteFilesMessage}>
            <div>{translate('DeleteContentFilesConfirmation')}</div>

            <ul>
              {contentFiles.map(({ id, relativePath, size }) => (
                <li key={id}>
                  <span className={styles.relativePath}>{relativePath}</span> (
                  {formatBytes(size)})
                </li>
              ))}
            </ul>

            <div className={styles.keptFolder}>
              <InlineMarkdown
                data={translate('DeleteGameKeepsFolder', { path })}
                blockClassName={styles.folderPath}
              />
            </div>
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>

        <Button kind={kinds.DANGER} onPress={handleDeleteGameConfirmed}>
          {translate('Delete')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default DeleteGameModalContent;
