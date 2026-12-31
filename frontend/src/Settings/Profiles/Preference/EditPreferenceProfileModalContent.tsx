import React, { useCallback, useEffect, useState } from 'react';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { inputTypes } from 'Helpers/Props';
import {
  PreferenceProfile,
  PreferredFormat,
  PreferredLanguage,
  PreferredRegion,
  useManagePlatform,
} from 'Platform/usePlatforms';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import CopyPreferenceProfileModal from './CopyPreferenceProfileModal';
import CustomFormatScores from './CustomFormatScores';
import {
  getFormatLabel,
  getLanguageLabel,
  getRegionLabel,
} from './preferenceLabels';
import PreferenceList from './PreferenceList';
import styles from './EditPreferenceProfileModalContent.module.css';

interface EditPreferenceProfileModalContentProps {
  id: number;
  onModalClose: () => void;
}

function EditPreferenceProfileModalContent({
  id,
  onModalClose,
}: EditPreferenceProfileModalContentProps) {
  const {
    item,
    validationErrors,
    isSaving,
    saveError,
    updateValue,
    saveProvider,
  } = useManagePlatform(id);

  const [isCopyModalOpen, setIsCopyModalOpen] = useState(false);

  const wasSaving = usePrevious(isSaving);
  const profile = item.preferenceProfile.value;
  const path = item.path?.value ?? '';
  const hasFormats = profile.formats.length > 0;
  const hasCustomFormats = profile.customFormatItems.length > 0;

  const getErrors = (name: keyof PreferenceProfile) =>
    validationErrors.filter(
      ({ propertyName }) =>
        propertyName.toLowerCase() === `preferenceprofile.${name}`.toLowerCase()
    );

  const languageErrors = getErrors('languages');
  const regionErrors = getErrors('regions');
  const formatErrors = hasFormats ? getErrors('formats') : [];
  const scoreErrors = hasCustomFormats ? getErrors('customFormatItems') : [];
  const minScoreErrors = hasCustomFormats
    ? getErrors('minCustomFormatScore')
    : [];

  const fieldErrors = [
    ...languageErrors,
    ...regionErrors,
    ...formatErrors,
    ...scoreErrors,
    ...minScoreErrors,
  ];

  const handleChange = useCallback(
    (changes: Partial<PreferenceProfile>) => {
      updateValue('preferenceProfile', { ...profile, ...changes });
    },
    [profile, updateValue]
  );

  // The input also calls this when it loses the focus: an empty path left as it is would remove the folder
  const handlePathChange = useCallback(
    ({ value }: InputChanged<string>) => {
      if (value !== path) {
        updateValue('path', value);
      }
    },
    [path, updateValue]
  );

  const handleLanguagesChange = useCallback(
    (languages: PreferredLanguage[]) => handleChange({ languages }),
    [handleChange]
  );

  const handleRegionsChange = useCallback(
    (regions: PreferredRegion[]) => handleChange({ regions }),
    [handleChange]
  );

  const handleFormatsChange = useCallback(
    (formats: PreferredFormat[]) => handleChange({ formats }),
    [handleChange]
  );

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => handleChange({ [name]: value }),
    [handleChange]
  );

  const handleCopyPress = useCallback(() => {
    setIsCopyModalOpen(true);
  }, []);

  const handleCopyModalClose = useCallback(() => {
    setIsCopyModalOpen(false);
  }, []);

  useEffect(() => {
    if (wasSaving && !isSaving && !saveError) {
      onModalClose();
    }
  }, [isSaving, wasSaving, saveError, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader subtitle={translate('EditPreferenceProfile')}>
        {item.name.value}
      </ModalHeader>

      <ModalBody>
        <Form
          validationErrors={validationErrors.filter(
            (error) => !fieldErrors.includes(error)
          )}
        >
          <FormRow>
            <FormLabel>{translate('PlatformFolder')}</FormLabel>
            <FormInputHelpText text={translate('PlatformFolderHelpText')} />
            {item.esDeFolder?.value ? (
              <FormInputHelpText
                text={translate('PlatformFolderEsDeHelpText', {
                  folder: item.esDeFolder.value,
                })}
              />
            ) : null}
            <FormInput
              type={inputTypes.PATH}
              name="path"
              includeFiles={false}
              {...item.path}
              value={path}
              onChange={handlePathChange}
            />
          </FormRow>

          <p className={styles.intro}>{translate('PreferenceProfileIntro')}</p>

          <div className={styles.lists}>
            <PreferenceList
              title={translate('Languages')}
              items={profile.languages}
              errors={languageErrors}
              getLabel={getLanguageLabel}
              onChange={handleLanguagesChange}
            />

            <PreferenceList
              title={translate('Regions')}
              items={profile.regions}
              errors={regionErrors}
              getLabel={getRegionLabel}
              onChange={handleRegionsChange}
            />

            {hasFormats ? (
              <PreferenceList
                title={translate('Formats')}
                items={profile.formats}
                errors={formatErrors}
                getLabel={getFormatLabel}
                onChange={handleFormatsChange}
              />
            ) : null}
          </div>

          <FormRow>
            <FormLabel>{translate('PreferVerifiedDumps')}</FormLabel>
            <FormInputHelpText
              text={translate('PreferVerifiedDumpsHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="preferVerifiedDump"
              value={profile.preferVerifiedDump}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('UpgradesAllowed')}</FormLabel>
            <FormInputHelpText text={translate('UpgradesAllowedHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="upgradeAllowed"
              value={profile.upgradeAllowed}
              onChange={handleInputChange}
            />
          </FormRow>

          {hasCustomFormats ? (
            <ModalSection title={translate('CustomFormats')}>
              <CustomFormatScores
                items={profile.customFormatItems}
                minScore={profile.minCustomFormatScore}
                errors={scoreErrors}
                minScoreErrors={minScoreErrors}
                onChange={handleChange}
              />
            </ModalSection>
          ) : null}
        </Form>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <Button className={styles.copyButton} onPress={handleCopyPress}>
          {translate('ApplyToOtherPlatforms')}
        </Button>

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerErrorButton
          isSpinning={isSaving}
          error={saveError}
          onPress={saveProvider}
        >
          {translate('Save')}
        </SpinnerErrorButton>
      </ModalFooter>

      <CopyPreferenceProfileModal
        isOpen={isCopyModalOpen}
        id={id}
        preferenceProfile={profile}
        changedPath={item.path?.pending ? path : undefined}
        isChanged={!!item.preferenceProfile.pending || !!item.path?.pending}
        onCopied={onModalClose}
        onModalClose={handleCopyModalClose}
      />
    </ModalContent>
  );
}

export default EditPreferenceProfileModalContent;
