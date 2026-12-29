import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Content from 'Content/Content';
import ContentTitleLink from 'Content/ContentTitleLink';
import Game from 'Game/Game';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import styles from './ContentTitleCellContent.module.css';

interface EpisodeTitleCellContentProps {
  episodes: Content[];
  isMultiSeason: boolean;
  series?: Game;
}

export default function EpisodeTitleCellContent({
  episodes,
  isMultiSeason,
  series,
}: EpisodeTitleCellContentProps) {
  if (episodes.length === 0 || !series) {
    return '-';
  }

  if (episodes.length === 1) {
    const episode = episodes[0];

    return (
      <ContentTitleLink
        contentId={episode.id}
        gameId={series.id}
        contentTitle={episode.title}
        contentEntity="contents"
      />
    );
  }

  return (
    <Popover
      anchor={
        <span className={styles.multiple}>{translate('MultipleEpisodes')}</span>
      }
      title={translate('EpisodeTitles')}
      body={
        <>
          {episodes.map((episode) => {
            return (
              <div key={episode.id} className={styles.row}>
                <div className={styles.episodeNumber}>
                  {isMultiSeason
                    ? `${episode.platformId}x${padNumber(
                        episode.contentNumber,
                        2
                      )}`
                    : episode.contentNumber}
                </div>

                <ContentTitleLink
                  contentId={episode.id}
                  gameId={series.id}
                  contentTitle={episode.title}
                  contentEntity="contents"
                />
              </div>
            );
          })}
        </>
      }
      position="right"
    />
  );
}
