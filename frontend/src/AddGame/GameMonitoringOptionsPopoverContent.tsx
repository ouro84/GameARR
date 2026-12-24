import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function GameMonitoringOptionsPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('MonitorAllContents')}
        data={translate('MonitorAllContentsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorFutureContents')}
        data={translate('MonitorFutureContentsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorMissingContents')}
        data={translate('MonitorMissingContentsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorExistingContents')}
        data={translate('MonitorExistingContentsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorRecentContents')}
        data={translate('MonitorRecentContentsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorNoContents')}
        data={translate('MonitorNoContentsDescription')}
      />
    </DescriptionList>
  );
}

export default GameMonitoringOptionsPopoverContent;
