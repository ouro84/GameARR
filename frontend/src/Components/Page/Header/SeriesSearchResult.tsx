import React from 'react';
import Label from 'Components/Label';
import GamePoster from 'Game/GamePoster';
import { kinds } from 'Helpers/Props';
import { Tag } from 'Tags/useTags';
import { SuggestedSeries } from './SeriesSearchInput';
import styles from './SeriesSearchResult.module.css';

interface Match {
  key: string;
  refIndex: number;
}

interface SeriesSearchResultProps extends SuggestedSeries {
  match: Match;
}

function SeriesSearchResult(props: SeriesSearchResultProps) {
  const { match, title, images, igdbId, tags } = props;

  let tag: Tag | null = null;

  if (match.key === 'tags.label') {
    tag = tags[match.refIndex];
  }

  return (
    <div className={styles.result}>
      <GamePoster
        className={styles.poster}
        images={images}
        lazy={false}
        overflow={true}
        title={title}
      />

      <div className={styles.titles}>
        <div className={styles.title}>{title}</div>

        {match.key === 'igdbId' && igdbId ? (
          <div className={styles.alternateTitle}>IgdbId: {igdbId}</div>
        ) : null}

        {tag ? (
          <div className={styles.tagContainer}>
            <Label key={tag.id} kind={kinds.INFO}>
              {tag.label}
            </Label>
          </div>
        ) : null}
      </div>
    </div>
  );
}

export default SeriesSearchResult;
