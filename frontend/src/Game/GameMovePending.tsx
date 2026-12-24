import React from 'react';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

interface GameMovePendingProps {
  className?: string;
  pendingPath: string;
}

function GameMovePending({ className, pendingPath }: GameMovePendingProps) {
  return (
    <Icon
      className={className}
      name={icons.PENDING}
      title={translate('SeriesMovePending', { path: pendingPath })}
    />
  );
}

export default GameMovePending;
