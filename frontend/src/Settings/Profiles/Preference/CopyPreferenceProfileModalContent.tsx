import React, { useCallback, useState } from 'react';
import Alert from 'Components/Alert';
import CheckInput from 'Components/Form/CheckInput';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import useModalCloseGuard from 'Helpers/Hooks/useModalCloseGuard';
import { kinds } from 'Helpers/Props';
import {
  getErrorMessages,
  PreferenceProfile,
  useCopyPreferenceProfile,
  usePlatforms,
} from 'Platform/usePlatforms';
import { CheckInputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './CopyPreferenceProfileModalContent.module.css';

export interface CopyPreferenceProfileModalContentProps {
  id: number;
  preferenceProfile: PreferenceProfile;
  changedPath?: string;
  isChanged: boolean;
  onCopied: () => void;
  onModalClose: () => void;
}

function CopyPreferenceProfileModalContent({
  id,
  preferenceProfile,
  changedPath,
  isChanged,
  onCopied,
  onModalClose,
}: CopyPreferenceProfileModalContentProps) {
  const { data: platforms } = usePlatforms();
  const {
    mutate,
    isPending,
    error,
    data: failures,
  } = useCopyPreferenceProfile();

  const [selectedIds, setSelectedIds] = useState<number[]>([]);
  const [isConfirmModalOpen, setIsConfirmModalOpen] = useState(false);

  const source = platforms.find((platform) => platform.id === id)!;
  const otherPlatforms = platforms.filter((platform) => platform.id !== id);
  const targets = otherPlatforms.filter((platform) =>
    selectedIds.includes(platform.id)
  );

  const isAllSelected = targets.length === otherPlatforms.length;

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setSelectedIds(value ? platforms.map((platform) => platform.id) : []);
    },
    [platforms]
  );

  const handleSelectedChange = useCallback(
    ({ name, value }: CheckInputChanged) => {
      const platformId = Number(name);

      setSelectedIds((current) =>
        value
          ? [...current, platformId]
          : current.filter((selectedId) => selectedId !== platformId)
      );
    },
    []
  );

  const handleApplyPress = useCallback(() => {
    setIsConfirmModalOpen(true);
  }, []);

  const handleConfirmModalClose = useCallback(() => {
    setIsConfirmModalOpen(false);
  }, []);

  const handleConfirm = useCallback(() => {
    setIsConfirmModalOpen(false);

    mutate(
      {
        source: { ...source, path: changedPath, preferenceProfile },
        isSourceChanged: isChanged,
        targets,
      },
      {
        onSuccess: (newFailures) => {
          if (newFailures.length) {
            // Only the platforms that failed are left to try again
            setSelectedIds(newFailures.map(({ platform }) => platform.id));
          } else {
            onCopied();
          }
        },
      }
    );
  }, [
    source,
    preferenceProfile,
    changedPath,
    isChanged,
    targets,
    mutate,
    onCopied,
  ]);

  // Closing while the platforms are being updated would hide the failures
  const handleClose = useCallback(() => {
    if (!isPending) {
      onModalClose();
    }
  }, [isPending, onModalClose]);

  useModalCloseGuard(handleClose);

  return (
    <ModalContent onModalClose={handleClose}>
      <ModalHeader subtitle={source.name}>
        {translate('ApplyToOtherPlatforms')}
      </ModalHeader>

      <ModalBody>
        {error ? (
          <Alert className={styles.alert} kind={kinds.DANGER}>
            {translate('ApplyToOtherPlatformsSourceError', {
              platform: source.name,
            })}{' '}
            {getErrorMessages(error).join(' ')}
          </Alert>
        ) : null}

        {failures?.length ? (
          <Alert className={styles.alert} kind={kinds.DANGER}>
            {translate('ApplyToOtherPlatformsPartialError')}

            <ul className={styles.failures}>
              {failures.map(({ platform, messages }) => (
                <li key={platform.id}>
                  {platform.name}: {messages.join(' ')}
                </li>
              ))}
            </ul>
          </Alert>
        ) : null}

        <p className={styles.help}>
          {translate('ApplyToOtherPlatformsHelpText', {
            platform: source.name,
          })}{' '}
          {isChanged
            ? translate('ApplyToOtherPlatformsUnsavedHelpText', {
                platform: source.name,
              })
            : null}
        </p>

        <label className={styles.selectAll}>
          <CheckInput
            containerClassName={styles.checkContainer}
            name="selectAll"
            value={isAllSelected || (targets.length ? null : false)}
            isDisabled={isPending}
            onChange={handleSelectAllChange}
          />
          {translate('SelectAll')}
        </label>

        <div className={styles.platforms}>
          {otherPlatforms.map((platform) => (
            <label key={platform.id} className={styles.platform}>
              <CheckInput
                containerClassName={styles.checkContainer}
                name={platform.id.toString()}
                value={selectedIds.includes(platform.id)}
                isDisabled={isPending}
                onChange={handleSelectedChange}
              />
              {platform.name}
            </label>
          ))}
        </div>
      </ModalBody>

      <ModalFooter>
        <Button isDisabled={isPending} onPress={onModalClose}>
          {translate('Cancel')}
        </Button>

        <SpinnerButton
          kind={kinds.PRIMARY}
          isSpinning={isPending}
          isDisabled={!targets.length}
          onPress={handleApplyPress}
        >
          {translate('Apply')}
        </SpinnerButton>
      </ModalFooter>

      <ConfirmModal
        isOpen={isConfirmModalOpen}
        title={translate('ApplyToOtherPlatforms')}
        message={
          <>
            <p>{translate('ApplyToOtherPlatformsConfirm')}</p>
            {targets.map((platform) => platform.name).join(', ')}
          </>
        }
        confirmLabel={translate('Apply')}
        cancelLabel={translate('Cancel')}
        onConfirm={handleConfirm}
        onCancel={handleConfirmModalClose}
      />
    </ModalContent>
  );
}

export default CopyPreferenceProfileModalContent;
