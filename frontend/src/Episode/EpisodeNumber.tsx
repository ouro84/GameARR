import React from 'react';
import padNumber from 'Utilities/Number/padNumber';
import styles from './EpisodeNumber.module.css';

export interface EpisodeNumberProps {
  seasonNumber: number;
  episodeNumber: number;
  showSeasonNumber?: boolean;
}

function EpisodeNumber(props: EpisodeNumberProps) {
  const { seasonNumber, episodeNumber, showSeasonNumber = false } = props;

  return (
    <span className={styles.episodeNumber}>
      <span>
        {showSeasonNumber && seasonNumber != null && (
          <>
            {seasonNumber}
            <span className={styles.separator}>x</span>
          </>
        )}

        {showSeasonNumber ? padNumber(episodeNumber, 2) : episodeNumber}
      </span>
    </span>
  );
}

export default EpisodeNumber;
