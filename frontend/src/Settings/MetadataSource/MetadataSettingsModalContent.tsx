import React from 'react';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import Igdb from './Igdb';
import TestIgdbKeysButton from './TestIgdbKeysButton';
import { useManageMetadataSourceSettings } from './useMetadataSourceSettings';

export interface MetadataSettingsModalContentProps {
  onModalClose: () => void;
}

function MetadataSettingsModalContent({
  onModalClose,
}: MetadataSettingsModalContentProps) {
  const {
    isFetching,
    isFetched,
    error,
    hasSettings,
    settings,
    isSaving,
    saveError,
    isTesting,
    testError,
    validationErrors,
    validationWarnings,
    saveSettings,
    testKeys,
    updateSetting,
  } = useManageMetadataSourceSettings(onModalClose);

  const isReady = hasSettings && isFetched && !error;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('MetadataSettings')}</ModalHeader>

      <ModalBody>
        {isFetching && !isFetched ? <LoadingIndicator /> : null}

        {!isFetching && error ? (
          <Alert kind={kinds.DANGER}>
            {translate('MetadataSourceSettingsLoadError')}
          </Alert>
        ) : null}

        {saveError ? (
          <Alert kind={kinds.DANGER}>
            {translate('MetadataSettingsSaveError')}
          </Alert>
        ) : null}

        {isReady ? (
          <Form
            validationErrors={validationErrors}
            validationWarnings={validationWarnings}
          >
            <Igdb settings={settings} updateSetting={updateSetting} />
          </Form>
        ) : null}
      </ModalBody>

      <ModalFooter>
        {isReady ? (
          <TestIgdbKeysButton
            isTesting={isTesting}
            testError={testError}
            onPress={testKeys}
          />
        ) : null}

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerButton
          kind={kinds.PRIMARY}
          isSpinning={isSaving}
          isDisabled={!isReady}
          onPress={saveSettings}
        >
          {translate('Save')}
        </SpinnerButton>
      </ModalFooter>
    </ModalContent>
  );
}

export default MetadataSettingsModalContent;
