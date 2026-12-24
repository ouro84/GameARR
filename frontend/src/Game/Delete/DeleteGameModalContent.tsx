import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { Statistics } from 'Game/Game';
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
  const { title, path, statistics = {} as Statistics } = useGame(gameId)!;

  const { addImportListExclusion } = useGameDeleteOptions();
  const { contentFileCount = 0, sizeOnDisk = 0 } = statistics;
  const [deleteFiles, setDeleteFiles] = useState(false);

  const { deleteGame } = useDeleteGame(gameId, {
    deleteFiles,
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
      <ModalHeader>
        {translate('DeleteSeriesModalHeader', { title })}
      </ModalHeader>

      <ModalBody>
        <div className={styles.pathContainer}>
          <Icon className={styles.pathIcon} name={icons.FOLDER} />

          {path}
        </div>

        <FormRow>
          <FormLabel>{translate('AddListExclusion')}</FormLabel>

          <FormInputHelpText
            text={translate('AddListExclusionSingleSeriesHelpText')}
          />
          <FormInput
            type={inputTypes.CHECK}
            name="addImportListExclusion"
            value={addImportListExclusion}
            onChange={handleDeleteOptionChange}
          />
        </FormRow>

        <FormRow>
          <FormLabel>
            {contentFileCount === 0
              ? translate('DeleteSeriesFolder')
              : translate('DeleteEpisodesFiles', {
                  episodeFileCount: contentFileCount,
                })}
          </FormLabel>

          <FormInputHelpText
            text={
              contentFileCount === 0
                ? translate('DeleteSeriesFolderHelpText')
                : translate('DeleteEpisodesFilesHelpText')
            }
          />
          <FormInput
            type={inputTypes.CHECK}
            name="deleteFiles"
            value={deleteFiles}
            kind={kinds.DANGER}
            onChange={handleDeleteFilesChange}
          />
        </FormRow>

        {deleteFiles ? (
          <div className={styles.deleteFilesMessage}>
            <div>
              <InlineMarkdown
                data={translate('DeleteSeriesFolderConfirmation', { path })}
                blockClassName={styles.folderPath}
              />
            </div>

            {contentFileCount ? (
              <div className={styles.deleteCount}>
                {translate('DeleteSeriesFolderEpisodeCount', {
                  episodeFileCount: contentFileCount,
                  size: formatBytes(sizeOnDisk),
                })}
              </div>
            ) : null}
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
