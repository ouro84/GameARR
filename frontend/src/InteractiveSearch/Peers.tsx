import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

function getKind(seeders: number = 0) {
  if (seeders > 50) {
    return kinds.PRIMARY;
  }

  if (seeders > 10) {
    return kinds.INFO;
  }

  if (seeders > 0) {
    return kinds.WARNING;
  }

  return kinds.DANGER;
}

interface PeersProps {
  seeders?: number;
  leechers?: number;
}

function Peers(props: PeersProps) {
  const { seeders, leechers } = props;

  const kind = getKind(seeders);

  return (
    <Label
      kind={kind}
      title={translate('PeersTooltip', {
        seeders: seeders ?? translate('Unknown'),
        leechers: leechers ?? translate('Unknown'),
      })}
    >
      {seeders == null ? '-' : seeders} / {leechers == null ? '-' : leechers}
    </Label>
  );
}

export default Peers;
