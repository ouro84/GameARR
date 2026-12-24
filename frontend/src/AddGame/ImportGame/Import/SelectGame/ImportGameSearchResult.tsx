import classNames from 'classnames';
import React, { useCallback, useEffect, useRef } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import useExistingGame from 'Game/useExistingGame';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import ImportGameTitle from './ImportGameTitle';
import styles from './ImportGameSearchResult.module.css';

interface ImportGameSearchResultProps {
  id: string;
  tvdbId: number;
  title: string;
  year: number;
  network?: string;
  isHighlighted: boolean;
  onPress: (tvdbId: number) => void;
}

function ImportGameSearchResult({
  id,
  tvdbId,
  title,
  year,
  network,
  isHighlighted,
  onPress,
}: ImportGameSearchResultProps) {
  const existingGame = useExistingGame(tvdbId);

  const rowRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (isHighlighted) {
      rowRef.current?.scrollIntoView({ block: 'nearest' });
    }
  }, [isHighlighted]);

  const handlePress = useCallback(() => {
    onPress(tvdbId);
  }, [tvdbId, onPress]);

  return (
    <div
      ref={rowRef}
      className={classNames(
        styles.container,
        isHighlighted ? styles.highlighted : undefined
      )}
      role="row"
      id={id}
      aria-selected={isHighlighted}
    >
      <div className={styles.gameCell} role="gridcell">
        <Link className={styles.game} onPress={handlePress}>
          <ImportGameTitle
            title={title}
            year={year}
            network={network}
            isExistingGame={!!existingGame}
          />
        </Link>
      </div>

      <div className={styles.tvdbLinkCell} role="gridcell">
        <IconButton
          className={styles.tvdbLink}
          iconClassName={styles.tvdbLinkIcon}
          name={icons.EXTERNAL_LINK}
          size={16}
          to={`https://www.thetvdb.com/?tab=series&id=${tvdbId}`}
          title={translate('ViewSeriesOnTvdb', { title })}
          aria-label={translate('ViewSeriesOnTvdb', { title })}
        />
      </div>
    </div>
  );
}

export default ImportGameSearchResult;
