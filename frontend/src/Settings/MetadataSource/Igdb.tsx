import React, { useCallback } from 'react';
import FieldSet from 'Components/FieldSet';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import { PendingSection } from 'typings/pending';
import translate from 'Utilities/String/translate';
import { MetadataSourceSettingsModel } from './useMetadataSourceSettings';

interface IgdbProps {
  settings: PendingSection<MetadataSourceSettingsModel>;
  updateSetting: (
    key: 'igdbClientId' | 'igdbClientSecret',
    value: string
  ) => void;
  children?: React.ReactNode;
}

function Igdb({ settings, updateSetting, children }: IgdbProps) {
  const {
    igdbClientId,
    igdbClientSecret,
    igdbClientIdFromEnvironment,
    igdbClientSecretFromEnvironment,
  } = settings;

  const handleClientIdChange = useCallback(
    ({ value }: InputChanged<string>) => {
      updateSetting('igdbClientId', value);
    },
    [updateSetting]
  );

  const handleClientSecretChange = useCallback(
    ({ value }: InputChanged<string>) => {
      updateSetting('igdbClientSecret', value);
    },
    [updateSetting]
  );

  return (
    <FieldSet
      legend={translate('Igdb')}
      caption={
        <InlineMarkdown
          data={translate('IgdbCaption', {
            igdbUrl: 'https://www.igdb.com',
            twitchUrl: 'https://dev.twitch.tv/console/apps',
          })}
        />
      }
    >
      <FormRow>
        <FormLabel>{translate('IgdbClientId')}</FormLabel>
        <FormInputHelpText
          text={
            igdbClientIdFromEnvironment.value
              ? translate('SetByEnvironmentVariable', {
                  variable: 'IGDB_CLIENT_ID',
                })
              : undefined
          }
          isWarning={true}
        />
        <FormInput
          type={inputTypes.TEXT}
          name="igdbClientId"
          readOnly={igdbClientIdFromEnvironment.value}
          onChange={handleClientIdChange}
          {...igdbClientId}
        />
      </FormRow>

      <FormRow>
        <FormLabel>{translate('IgdbClientSecret')}</FormLabel>
        <FormInputHelpText
          text={
            igdbClientSecretFromEnvironment.value
              ? translate('SetByEnvironmentVariable', {
                  variable: 'IGDB_CLIENT_SECRET',
                })
              : translate('IgdbClientSecretHelpText')
          }
          isWarning={igdbClientSecretFromEnvironment.value}
        />
        <FormInput
          type={inputTypes.PASSWORD}
          name="igdbClientSecret"
          readOnly={igdbClientSecretFromEnvironment.value}
          onChange={handleClientSecretChange}
          {...igdbClientSecret}
        />
      </FormRow>

      {children}
    </FieldSet>
  );
}

export default Igdb;
