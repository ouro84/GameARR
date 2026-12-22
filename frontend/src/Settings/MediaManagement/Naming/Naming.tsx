import React, { useCallback, useEffect, useState } from 'react';
import Alert from 'Components/Alert';
import FieldSet from 'Components/FieldSet';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputButton from 'Components/Form/FormInputButton';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import useDebounce from 'Helpers/Hooks/useDebounce';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { inputTypes, kinds, sizes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import NamingModal, { NamingModalOptions } from './NamingModal';
import {
  NamingSettingsModel,
  useManageNamingSettings,
  useNamingExamples,
} from './useNamingSettings';
import styles from './Naming.module.css';

interface NamingProps {
  setChildSave: (saveCallback: () => void) => void;
  onChildStateChange: (state: {
    isSaving: boolean;
    hasPendingChanges: boolean;
  }) => void;
}

function Naming({ setChildSave, onChildStateChange }: NamingProps) {
  const {
    settings,
    updateSetting,
    isFetching,
    error,
    hasSettings,
    hasPendingChanges,
    isSaving,
    saveSettings,
  } = useManageNamingSettings();

  const debouncedSettings = useDebounce(settings, 300);
  const { examples } = useNamingExamples(debouncedSettings);
  const examplesPopulated = !!examples;

  const [isNamingModalOpen, setNamingModalOpen, setNamingModalClosed] =
    useModalOpenState(false);
  const [namingModalOptions, setNamingModalOptions] =
    useState<NamingModalOptions | null>(null);

  const handleInputChange = useCallback(
    (change: InputChanged) => {
      const key = change.name as keyof NamingSettingsModel;

      updateSetting(key, change.value as NamingSettingsModel[typeof key]);
    },
    [updateSetting]
  );

  const handleStandardNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'standardContentFormat',
      season: true,
      episode: true,
      additional: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSeriesFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'gameFolderFormat',
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const handleSeasonFolderNamingModalOpenClick = useCallback(() => {
    setNamingModalOpen();

    setNamingModalOptions({
      name: 'portFolderFormat',
      season: true,
      seasonTitle: true,
    });
  }, [setNamingModalOpen, setNamingModalOptions]);

  const renameContents = hasSettings && settings.renameContents.value;
  const replaceIllegalCharacters =
    hasSettings && settings.replaceIllegalCharacters.value;

  const multiContentStyleOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Extend'), hint: 'S01E01-02-03' },
    { key: 1, value: translate('Duplicate'), hint: 'S01E01.S01E02' },
    { key: 2, value: translate('Repeat'), hint: 'S01E01E02E03' },
    { key: 3, value: translate('Scene'), hint: 'S01E01-E02-E03' },
    { key: 4, value: translate('Range'), hint: 'S01E01-03' },
    { key: 5, value: translate('PrefixedRange'), hint: 'S01E01-E03' },
  ];

  const colonReplacementOptions: EnhancedSelectInputValue<number>[] = [
    { key: 0, value: translate('Delete') },
    { key: 1, value: translate('ReplaceWithDash') },
    { key: 2, value: translate('ReplaceWithSpaceDash') },
    { key: 3, value: translate('ReplaceWithSpaceDashSpace') },
    {
      key: 4,
      value: translate('SmartReplace'),
      hint: translate('SmartReplaceHint'),
    },
    {
      key: 5,
      value: translate('Custom'),
      hint: translate('CustomColonReplacementFormatHint'),
    },
  ];

  const standardContentFormatHelpTexts = [];
  const standardContentFormatErrors = [];
  const gameFolderFormatHelpTexts = [];
  const gameFolderFormatErrors = [];
  const portFolderFormatHelpTexts = [];
  const portFolderFormatErrors = [];

  if (examplesPopulated) {
    if (examples.singleContentExample) {
      standardContentFormatHelpTexts.push(
        `${translate('SingleEpisode')}: ${examples.singleContentExample}`
      );
    } else {
      standardContentFormatErrors.push({
        message: translate('SingleEpisodeInvalidFormat'),
      });
    }

    if (examples.multiContentExample) {
      standardContentFormatHelpTexts.push(
        `${translate('MultiEpisode')}: ${examples.multiContentExample}`
      );
    } else {
      standardContentFormatErrors.push({
        message: translate('MultiEpisodeInvalidFormat'),
      });
    }

    if (examples.gameFolderExample) {
      gameFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.gameFolderExample}`
      );
    } else {
      gameFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }

    if (examples.portFolderExample) {
      portFolderFormatHelpTexts.push(
        `${translate('Example')}: ${examples.portFolderExample}`
      );
    } else {
      portFolderFormatErrors.push({ message: translate('InvalidFormat') });
    }
  }

  useEffect(() => {
    onChildStateChange({
      hasPendingChanges,
      isSaving,
    });
  }, [hasPendingChanges, isSaving, onChildStateChange]);

  useEffect(() => {
    setChildSave(saveSettings);
  }, [setChildSave, saveSettings]);

  return (
    <FieldSet
      legend={translate('EpisodeNaming')}
      caption={translate('EpisodeNamingCaption')}
    >
      {isFetching ? <LoadingIndicator /> : null}
      {!isFetching && error ? (
        <Alert kind={kinds.DANGER}>
          {translate('NamingSettingsLoadError')}
        </Alert>
      ) : null}
      {hasSettings && !isFetching && !error ? (
        <Form>
          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('RenameEpisodes')}</FormLabel>
            <FormInputHelpText text={translate('RenameEpisodesHelpText')} />
            <FormInput
              type={inputTypes.CHECK}
              name="renameContents"
              onChange={handleInputChange}
              {...settings.renameContents}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('ReplaceIllegalCharacters')}</FormLabel>
            <FormInputHelpText
              text={translate('ReplaceIllegalCharactersHelpText')}
            />
            <FormInput
              type={inputTypes.CHECK}
              name="replaceIllegalCharacters"
              onChange={handleInputChange}
              {...settings.replaceIllegalCharacters}
            />
          </FormRow>

          {replaceIllegalCharacters ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('ColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('ColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.SELECT}
                name="colonReplacementFormat"
                values={colonReplacementOptions}
                onChange={handleInputChange}
                {...settings.colonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {replaceIllegalCharacters &&
          settings.colonReplacementFormat.value === 5 ? (
            <FormRow size={sizes.MEDIUM}>
              <FormLabel>{translate('CustomColonReplacement')}</FormLabel>
              <FormInputHelpText
                text={translate('CustomColonReplacementFormatHelpText')}
              />
              <FormInput
                type={inputTypes.TEXT}
                name="customColonReplacementFormat"
                onChange={handleInputChange}
                {...settings.customColonReplacementFormat}
              />
            </FormRow>
          ) : null}

          {renameContents ? (
            <FormRow size={sizes.LARGE}>
              <FormLabel>{translate('StandardEpisodeFormat')}</FormLabel>

              {standardContentFormatHelpTexts.map((text, index) => (
                <FormInputHelpText key={index} text={text} />
              ))}

              <FormInput
                inputClassName={styles.namingInput}
                type={inputTypes.TEXT}
                name="standardContentFormat"
                buttons={
                  <FormInputButton onPress={handleStandardNamingModalOpenClick}>
                    ?
                  </FormInputButton>
                }
                onChange={handleInputChange}
                {...settings.standardContentFormat}
                errors={[
                  ...standardContentFormatErrors,
                  ...settings.standardContentFormat.errors,
                ]}
              />
            </FormRow>
          ) : null}

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SeriesFolderFormat')}</FormLabel>

            <FormInputHelpText text={translate('SeriesFolderFormatHelpText')} />

            {gameFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="gameFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSeriesFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.gameFolderFormat}
              errors={[
                ...gameFolderFormatErrors,
                ...settings.gameFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('SeasonFolderFormat')}</FormLabel>

            {portFolderFormatHelpTexts.map((text, index) => (
              <FormInputHelpText key={index} text={text} />
            ))}

            <FormInput
              inputClassName={styles.namingInput}
              type={inputTypes.TEXT}
              name="portFolderFormat"
              buttons={
                <FormInputButton
                  onPress={handleSeasonFolderNamingModalOpenClick}
                >
                  ?
                </FormInputButton>
              }
              onChange={handleInputChange}
              {...settings.portFolderFormat}
              errors={[
                ...portFolderFormatErrors,
                ...settings.portFolderFormat.errors,
              ]}
            />
          </FormRow>

          <FormRow size={sizes.MEDIUM}>
            <FormLabel>{translate('MultiEpisodeStyle')}</FormLabel>

            <FormInput
              type={inputTypes.SELECT}
              name="multiContentStyle"
              values={multiContentStyleOptions}
              onChange={handleInputChange}
              {...settings.multiContentStyle}
            />
          </FormRow>

          {namingModalOptions ? (
            <NamingModal
              isOpen={isNamingModalOpen}
              {...namingModalOptions}
              value={settings[namingModalOptions.name].value}
              onInputChange={handleInputChange}
              onModalClose={setNamingModalClosed}
            />
          ) : null}
        </Form>
      ) : null}
    </FieldSet>
  );
}

export default Naming;
