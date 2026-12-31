import React from 'react';
import Label from 'Components/Label';
import GamePoster from 'Game/GamePoster';
import { kinds } from 'Helpers/Props';
import { Tag } from 'Tags/useTags';
import { SuggestedGame } from './GameSearchInput';
import styles from './GameSearchResult.module.css';

interface Match {
  key: string;
  refIndex: number;
}

interface GameSearchResultProps extends SuggestedGame {
  match: Match;
}

function GameSearchResult(props: GameSearchResultProps) {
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

export default GameSearchResult;
