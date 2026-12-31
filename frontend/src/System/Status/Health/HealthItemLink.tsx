import React from 'react';
import IconButton from 'Components/Link/IconButton';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

interface HealthItemLinkProps {
  source: string;
}

function HealthItemLink(props: HealthItemLinkProps) {
  const { source } = props;

  switch (source) {
    case 'IndexerRssCheck':
    case 'IndexerSearchCheck':
    case 'IndexerStatusCheck':
    case 'IndexerJackettAllCheck':
    case 'IndexerLongTermStatusCheck':
      return (
        <IconButton
          name={icons.SETTINGS}
          title={translate('IndexerSettings')}
          aria-label={translate('IndexerSettings')}
          to="/settings/indexers"
        />
      );
    case 'DownloadClientCheck':
    case 'DownloadClientStatusCheck':
    case 'ImportMechanismCheck':
      return (
        <IconButton
          name={icons.SETTINGS}
          title={translate('DownloadClientSettings')}
          aria-label={translate('DownloadClientSettings')}
          to="/settings/downloadclients"
        />
      );
    case 'NotificationStatusCheck':
      return (
        <IconButton
          name={icons.SETTINGS}
          title={translate('ConnectSettings')}
          aria-label={translate('ConnectSettings')}
          to="/settings/connect"
        />
      );
    case 'IgdbKeysCheck':
      return (
        <IconButton
          name={icons.SETTINGS}
          title={translate('MetadataSourceSettings')}
          aria-label={translate('MetadataSourceSettings')}
          to="/settings/metadatasource"
        />
      );
    case 'PlatformFolderCheck':
      return (
        <IconButton
          name={icons.SETTINGS}
          title={translate('PreferenceProfiles')}
          aria-label={translate('PreferenceProfiles')}
          to="/settings/profiles"
        />
      );
    default:
      return null;
  }
}

export default HealthItemLink;
