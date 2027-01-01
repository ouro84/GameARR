import React, { useCallback } from 'react';
import Link from 'Components/Link/Link';
import SpinnerIcon from 'Components/SpinnerIcon';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import { useGame, useTogglePortMonitored } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { GamePort } from './getGamePorts';
import styles from './GamePorts.module.css';

interface GamePortTagProps {
  port: GamePort;
}

function GamePortTag({ port }: GamePortTagProps) {
  const { platform, content } = port;
  const { gameId, platformId, releaseDate } = content;
  const { monitored: gameMonitored } = useGame(gameId)!;
  const { togglePortMonitored, isTogglingPortMonitored } =
    useTogglePortMonitored(gameId);

  const label = translate('MonitorPort', { port: platform });

  const handlePress = useCallback(() => {
    togglePortMonitored({ platformId, monitored: true });
  }, [platformId, togglePortMonitored]);

  return (
    <li>
      <Link
        className={styles.tag}
        title={
          gameMonitored ? label : translate('ToggleMonitoredGameUnmonitored')
        }
        aria-label={label}
        isDisabled={!gameMonitored || isTogglingPortMonitored}
        onPress={handlePress}
      >
        <SpinnerIcon
          name={icons.MONITORED}
          isSpinning={isTogglingPortMonitored}
        />

        <span className={styles.tagName}>{platform}</span>

        <RelativeDateCell
          className={styles.tagDate}
          component="span"
          date={releaseDate}
        />
      </Link>
    </li>
  );
}

export default GamePortTag;
