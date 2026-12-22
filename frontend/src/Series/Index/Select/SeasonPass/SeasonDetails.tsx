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
        const { platformId, monitored, statistics } = season;

        return (
          <SeasonPassSeason
            key={platformId}
            seriesId={seriesId}
            seasonNumber={platformId}
            monitored={monitored}
            statistics={statistics}
          />
        );
      })}
    </div>
  );
}

export default SeasonDetails;
