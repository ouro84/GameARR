import classNames from 'classnames';
import React, { useCallback } from 'react';
import Alert from 'Components/Alert';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import ClipboardButton from 'Components/Link/ClipboardButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import Popover from 'Components/Tooltip/Popover';
import ContentFormats from 'Content/ContentFormats';
import getReleaseCriteriaSummary from 'Content/getReleaseCriteriaSummary';
import IndexerFlags from 'Content/IndexerFlags';
import { ContentFile } from 'ContentFile/ContentFile';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons, kinds, sizes } from 'Helpers/Props';
import { ApiError } from 'Utilities/Fetch/fetchJson';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import styles from './ContentFileCard.module.css';

interface ContentFileCardProps {
  contentFile: ContentFile;
  deleteError: ApiError | null;
  isUnlinking: boolean;
  unlinkError: ApiError | null;
  onDeleteContentFile(): void;
  onUnlinkContentFile(onSuccess: () => void): void;
  onUnlinkModalClose(): void;
}

function getSeparatorIndex(path: string) {
  return Math.max(path.lastIndexOf('/'), path.lastIndexOf('\\'));
}

function getFileName(path: string) {
  return path.slice(getSeparatorIndex(path) + 1);
}

function getFolder(path: string) {
  const index = getSeparatorIndex(path);

  if (index === -1) {
    return '';
  }

  const isRoot = index === 0 || path[index - 1] === ':';

  return path.slice(0, isRoot ? index + 1 : index);
}

interface FileChipProps {
  label: string;
  className?: string;
  title?: string;
  children: React.ReactNode;
}

function FileChip({ label, className, title, children }: FileChipProps) {
  return (
    <span className={classNames(styles.chip, className)} title={title}>
      <span className={styles.chipLabel}>{label}</span>
      <span className={styles.chipValue}>{children}</span>
    </span>
  );
}

function ContentFileCard({
  contentFile,
  deleteError,
  isUnlinking,
  unlinkError,
  onDeleteContentFile,
  onUnlinkContentFile,
  onUnlinkModalClose,
}: ContentFileCardProps) {
  const {
    path,
    size,
    languages,
    criteria,
    cutoffNotMet,
    customFormats,
    customFormatScore,
    releaseGroup,
    indexerFlags,
  } = contentFile;

  const [
    isRemoveContentFileModalOpen,
    setRemoveContentFileModalOpen,
    setRemoveContentFileModalClosed,
  ] = useModalOpenState(false);

  const handleRemoveContentFilePress = useCallback(() => {
    onDeleteContentFile();
    setRemoveContentFileModalClosed();
  }, [onDeleteContentFile, setRemoveContentFileModalClosed]);

  const [
    isUnlinkContentFileModalOpen,
    setUnlinkContentFileModalOpen,
    setUnlinkContentFileModalClosed,
  ] = useModalOpenState(false);

  // The modal stays open until the server answers, so that a refusal is read
  const handleUnlinkContentFileConfirm = useCallback(() => {
    onUnlinkContentFile(setUnlinkContentFileModalClosed);
  }, [onUnlinkContentFile, setUnlinkContentFileModalClosed]);

  const handleUnlinkContentFileCancel = useCallback(() => {
    if (!isUnlinking) {
      onUnlinkModalClose();
      setUnlinkContentFileModalClosed();
    }
  }, [isUnlinking, onUnlinkModalClose, setUnlinkContentFileModalClosed]);

  const folder = getFolder(path);

  const languageNames = languages.map(({ name }) => name).join(' · ');

  const score = formatCustomFormatScore(
    customFormatScore,
    customFormats.length
  );

  return (
    <div className={styles.card}>
      <div className={styles.header}>
        <div className={styles.fileInfo}>
          <div className={styles.fileName}>{getFileName(path)}</div>

          <div className={styles.folder}>
            <span className={styles.folderIcon}>
              <Icon name={icons.FOLDER} size={13} />
            </span>

            <span className={styles.folderPath}>{folder}</span>

            <ClipboardButton
              className={styles.copyButton}
              value={path}
              kind={kinds.DEFAULT}
            />
          </div>
        </div>

        <div className={styles.actions}>
          <Button
            className={styles.iconButton}
            kind={kinds.DEFAULT}
            size={sizes.SMALL}
            outline={true}
            title={translate('UnlinkContentFileFromGame')}
            aria-label={translate('UnlinkContentFileFromGame')}
            onPress={setUnlinkContentFileModalOpen}
          >
            <Icon name={icons.UNLINK} size={13} />
          </Button>

          <Button
            className={styles.iconButton}
            kind={kinds.DANGER}
            size={sizes.SMALL}
            outline={true}
            title={translate('DeleteContentFromDisk')}
            aria-label={translate('DeleteContentFromDisk')}
            onPress={setRemoveContentFileModalOpen}
          >
            <Icon name={icons.DELETE} size={13} />
          </Button>
        </div>
      </div>

      {deleteError ? (
        <Alert kind={kinds.DANGER}>
          {getErrorMessage(deleteError, translate('DeleteContentFileError'))}
        </Alert>
      ) : null}

      <div className={styles.chips}>
        <FileChip label={translate('Size')}>{formatBytes(size)}</FileChip>

        <FileChip
          label={translate('Criteria')}
          title={cutoffNotMet ? translate('PreferenceCutoffNotMet') : undefined}
        >
          {getReleaseCriteriaSummary(criteria)}
          {cutoffNotMet ? (
            <Icon
              className={styles.cutoffIcon}
              name={icons.UPGRADE}
              size={12}
            />
          ) : null}
        </FileChip>

        {languageNames ? (
          <FileChip label={translate('Languages')}>{languageNames}</FileChip>
        ) : null}

        {releaseGroup ? (
          <FileChip label={translate('Group')}>{releaseGroup}</FileChip>
        ) : null}

        {indexerFlags ? (
          <FileChip label={translate('IndexerFlags')}>
            <Popover
              anchor={<Icon name={icons.FLAG} />}
              title={translate('IndexerFlags')}
              body={<IndexerFlags indexerFlags={indexerFlags} />}
              position="top"
            />
          </FileChip>
        ) : null}
      </div>

      {customFormats.length ? (
        <div className={styles.formats}>
          <span className={styles.formatsLabel}>
            {translate('CustomFormats')}
          </span>

          <span
            className={classNames(
              styles.scoreValue,
              customFormatScore > 0 && styles.positive,
              customFormatScore < 0 && styles.negative
            )}
            title={translate('CustomFormatScore')}
          >
            {score}
          </span>

          <div className={styles.formatList}>
            <ContentFormats formats={customFormats} />
          </div>
        </div>
      ) : null}

      <ConfirmModal
        isOpen={isRemoveContentFileModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteContentFile')}
        message={translate('DeleteContentFileMessage', { path })}
        confirmLabel={translate('Delete')}
        onConfirm={handleRemoveContentFilePress}
        onCancel={setRemoveContentFileModalClosed}
      />

      <ConfirmModal
        isOpen={isUnlinkContentFileModalOpen}
        kind={kinds.PRIMARY}
        title={translate('UnlinkContentFile')}
        message={
          <>
            {translate('UnlinkContentFileMessage', { path })}

            {unlinkError ? (
              <Alert kind={kinds.DANGER}>
                {getErrorMessage(
                  unlinkError,
                  translate('UnlinkContentFileError')
                )}
              </Alert>
            ) : null}
          </>
        }
        confirmLabel={translate('Unlink')}
        isSpinning={isUnlinking}
        onConfirm={handleUnlinkContentFileConfirm}
        onCancel={handleUnlinkContentFileCancel}
      />
    </div>
  );
}

export default ContentFileCard;
