import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import StatusIndicator from 'Components/StatusIndicator';
import VirtualTableRowCell from 'Components/Table/Cells/TableRowCell';
import { GameStatus } from 'Game/Game';
import { getGameStatusDetails } from 'Game/GameStatus';
import { useToggleGameMonitored } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './GameStatusCell.module.css';

interface GameStatusCellProps {
  className: string;
  gameId: number;
  monitored: boolean;
  status: GameStatus;
  isSelectMode: boolean;
  component?: React.ElementType;
}

function GameStatusCell({
  className,
  gameId,
  monitored,
  status,
  isSelectMode,
  component: Component = VirtualTableRowCell,
  ...otherProps
}: GameStatusCellProps) {
  const statusDetails = getGameStatusDetails(status);
  const { toggleGameMonitored, isTogglingGameMonitored } =
    useToggleGameMonitored(gameId);

  const onMonitoredPress = useCallback(() => {
    toggleGameMonitored({ monitored: !monitored });
  }, [monitored, toggleGameMonitored]);

  return (
    <Component className={className} {...otherProps}>
      {isSelectMode ? (
        <MonitorToggleButton
          className={styles.statusIcon}
          monitored={monitored}
          isSaving={isTogglingGameMonitored}
          onPress={onMonitoredPress}
        />
      ) : (
        <StatusIndicator
          className={styles.statusIcon}
          label={
            monitored
              ? translate('SeriesIsMonitored')
              : translate('SeriesIsUnmonitored')
          }
          title={
            monitored
              ? translate('SeriesIsMonitored')
              : translate('SeriesIsUnmonitored')
          }
        >
          <Icon name={icons.MONITORED} filled={monitored} />
        </StatusIndicator>
      )}

      <StatusIndicator
        className={styles.statusIcon}
        label={statusDetails.message}
        title={`${statusDetails.title}: ${statusDetails.message}`}
      >
        <Icon name={statusDetails.icon} />
      </StatusIndicator>
    </Component>
  );
}

export default GameStatusCell;
