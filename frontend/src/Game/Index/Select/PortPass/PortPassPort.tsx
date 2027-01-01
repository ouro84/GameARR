import classNames from 'classnames';
import React, { useCallback } from 'react';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import { Statistics } from 'Game/Game';
import { useTogglePortMonitored } from 'Game/useGames';
import useGetPlatformName from 'Platform/useGetPlatformName';
import translate from 'Utilities/String/translate';
import styles from './PortPassPort.module.css';

interface PortPassPortProps {
  gameId: number;
  platformId: number;
  monitored: boolean;
  statistics: Statistics;
}

function PortPassPort(props: PortPassPortProps) {
  const {
    gameId,
    platformId,
    monitored,
    statistics = {
      contentFileCount: 0,
      totalContentCount: 0,
      percentOfContents: 0,
    },
  } = props;

  const { contentFileCount, totalContentCount, percentOfContents } = statistics;

  const getPlatformName = useGetPlatformName();
  const { togglePortMonitored, isTogglingPortMonitored } =
    useTogglePortMonitored(gameId);
  const onPortMonitoredPress = useCallback(() => {
    togglePortMonitored({ platformId, monitored: !monitored });
  }, [platformId, monitored, togglePortMonitored]);

  return (
    <div className={styles.port}>
      <div className={styles.info}>
        <MonitorToggleButton
          monitored={monitored}
          isSaving={isTogglingPortMonitored}
          onPress={onPortMonitoredPress}
        />

        <span>{getPlatformName(platformId)}</span>
      </div>

      <div
        className={classNames(
          styles.contents,
          percentOfContents === 100 && styles.allContents
        )}
        title={translate('PortContentsDownloaded', {
          contentFileCount,
          totalContentCount,
        })}
      >
        {totalContentCount === 0
          ? '0/0'
          : `${contentFileCount}/${totalContentCount}`}
      </div>
    </div>
  );
}

export default PortPassPort;
