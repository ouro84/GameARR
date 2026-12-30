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
    case 'RootFolderCheck':
      return (
        <IconButton
          name={icons.GAME}
          title={translate('Games')}
          aria-label={translate('Games')}
          to="/game"
        />
      );
    case 'UpdateCheck':
      return (
        <IconButton
          name={icons.UPDATE}
          title={translate('Updates')}
          aria-label={translate('Updates')}
          to="/system/updates"
        />
      );
    default:
      return null;
  }
}

export default HealthItemLink;
