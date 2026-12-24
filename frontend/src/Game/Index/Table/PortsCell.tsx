import React from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Popover from 'Components/Tooltip/Popover';
import { Port } from 'Game/Game';
import PortDetails from 'Game/Index/Select/PortPass/PortDetails';
import translate from 'Utilities/String/translate';
import styles from './PortsCell.module.css';

interface GameStatusCellProps {
  className: string;
  gameId: number;
  portCount: number;
  ports: Port[];
  isSelectMode: boolean;
}

function PortsCell(props: GameStatusCellProps) {
  const { className, gameId, portCount, ports, isSelectMode, ...otherProps } =
    props;

  return (
    <VirtualTableRowCell className={className} {...otherProps}>
      {isSelectMode ? (
        <Popover
          className={styles.portCount}
          anchor={portCount}
          title={translate('SeasonDetails')}
          body={<PortDetails gameId={gameId} ports={ports} />}
          position="left"
        />
      ) : (
        portCount
      )}
    </VirtualTableRowCell>
  );
}

export default PortsCell;
