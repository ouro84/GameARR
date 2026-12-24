import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';

function GameMonitorNewItemsOptionsPopoverContent() {
  return (
    <DescriptionList>
      <DescriptionListItem
        title={translate('MonitorAllPorts')}
        data={translate('MonitorAllPortsDescription')}
      />

      <DescriptionListItem
        title={translate('MonitorNoNewPorts')}
        data={translate('MonitorNoNewPortsDescription')}
      />
    </DescriptionList>
  );
}

export default GameMonitorNewItemsOptionsPopoverContent;
