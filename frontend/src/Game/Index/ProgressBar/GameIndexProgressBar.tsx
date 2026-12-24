import React, { useMemo } from 'react';
import { useQueueDetailsForSeries } from 'Activity/Queue/Details/QueueDetailsProvider';
import ProgressBar from 'Components/ProgressBar';
import { GameStatus } from 'Game/Game';
import { sizes } from 'Helpers/Props';
import getProgressBarKind from 'Utilities/Series/getProgressBarKind';
import translate from 'Utilities/String/translate';
import styles from './GameIndexProgressBar.module.css';

interface GameIndexProgressBarProps {
  gameId: number;
  monitored: boolean;
  status: GameStatus;
  contentCount: number;
  contentFileCount: number;
  totalContentCount: number;
  width: number;
  detailedProgressBar: boolean;
  isStandalone: boolean;
}

function GameIndexProgressBar(props: GameIndexProgressBarProps) {
  const {
    gameId,
    monitored,
    status,
    contentCount,
    contentFileCount,
    totalContentCount,
    width,
    detailedProgressBar,
    isStandalone,
  } = props;

  const queueDetails = useQueueDetailsForSeries(gameId);

  const containerClassName = useMemo(() => {
    if (isStandalone) {
      return undefined;
    }

    if (detailedProgressBar) {
      return styles.progressDetailed;
    }

    return styles.progress;
  }, [isStandalone, detailedProgressBar]);

  const newDownloads = queueDetails.count - queueDetails.episodesWithFiles;
  const progress = contentCount ? (contentFileCount / contentCount) * 100 : 100;
  const text = newDownloads
    ? `${contentFileCount} + ${newDownloads} / ${contentCount}`
    : `${contentFileCount} / ${contentCount}`;

  return (
    <ProgressBar
      className={
        detailedProgressBar ? styles.progressBarDetailed : styles.progressBar
      }
      containerClassName={containerClassName}
      progress={progress}
      kind={getProgressBarKind(
        status,
        monitored,
        progress,
        queueDetails.count > 0
      )}
      size={detailedProgressBar ? sizes.MEDIUM : sizes.SMALL}
      showText={detailedProgressBar}
      text={text}
      title={translate('SeriesProgressBarText', {
        episodeFileCount: contentFileCount,
        episodeCount: contentCount,
        totalEpisodeCount: totalContentCount,
        downloadingCount: queueDetails.count,
      })}
      width={width}
    />
  );
}

export default GameIndexProgressBar;
