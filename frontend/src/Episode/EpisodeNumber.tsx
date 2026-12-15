import React from 'react';
import Icon from 'Components/Icon';
import { icons, kinds } from 'Helpers/Props';
import { SeriesType } from 'Series/Series';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import styles from './EpisodeNumber.module.css';

export interface EpisodeNumberProps {
  seasonNumber: number;
  episodeNumber: number;
  absoluteEpisodeNumber?: number;
  seriesType?: SeriesType;
  showSeasonNumber?: boolean;
}

function EpisodeNumber(props: EpisodeNumberProps) {
  const {
    seasonNumber,
    episodeNumber,
    absoluteEpisodeNumber,
    seriesType,
    showSeasonNumber = false,
  } = props;

  const isMissingAbsoluteNumber =
    seriesType === 'anime' && !absoluteEpisodeNumber;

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

        {seriesType === 'anime' && !!absoluteEpisodeNumber && (
          <span className={styles.absoluteEpisodeNumber}>
            ({absoluteEpisodeNumber})
          </span>
        )}
      </span>

      {isMissingAbsoluteNumber ? (
        <Icon
          titleWrapperClassName={styles.warning}
          name={icons.WARNING}
          kind={kinds.WARNING}
          title={translate('EpisodeMissingAbsoluteNumber')}
        />
      ) : null}
    </span>
  );
}

export default EpisodeNumber;
