import React from 'react';
import { Season } from 'Series/Series';
import SeasonPassSeason from './SeasonPassSeason';
import styles from './SeasonDetails.module.css';

interface SeasonDetailsProps {
  seriesId: number;
  seasons: Season[];
}

function SeasonDetails(props: SeasonDetailsProps) {
  const { seriesId, seasons } = props;

  return (
    <div className={styles.seasons}>
      {seasons.map((season) => {
        const { seasonNumber, monitored, statistics } = season;

        return (
          <SeasonPassSeason
            key={seasonNumber}
            seriesId={seriesId}
            seasonNumber={seasonNumber}
            monitored={monitored}
            statistics={statistics}
          />
        );
      })}
    </div>
  );
}

export default SeasonDetails;
