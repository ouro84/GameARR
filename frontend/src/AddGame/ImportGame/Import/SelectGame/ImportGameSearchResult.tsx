import classNames from 'classnames';
import React, { useCallback, useEffect, useRef } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import getIgdbUrl from 'Game/getIgdbUrl';
import useExistingGame from 'Game/useExistingGame';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import ImportGameTitle from './ImportGameTitle';
import styles from './ImportGameSearchResult.module.css';

interface ImportGameSearchResultProps {
  id: string;
  igdbId: number;
  title: string;
  titleSlug: string;
  year: number;
  publisher?: string;
  isHighlighted: boolean;
  onPress: (igdbId: number) => void;
}

function ImportGameSearchResult({
  id,
  igdbId,
  title,
  titleSlug,
  year,
  publisher,
  isHighlighted,
  onPress,
}: ImportGameSearchResultProps) {
  const existingGame = useExistingGame(igdbId);

  const rowRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (isHighlighted) {
      rowRef.current?.scrollIntoView({ block: 'nearest' });
    }
  }, [isHighlighted]);

  const handlePress = useCallback(() => {
    onPress(igdbId);
  }, [igdbId, onPress]);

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
            publisher={publisher}
            isExistingGame={!!existingGame}
          />
        </Link>
      </div>

      <div className={styles.igdbLinkCell} role="gridcell">
        <IconButton
          className={styles.igdbLink}
          iconClassName={styles.igdbLinkIcon}
          name={icons.EXTERNAL_LINK}
          size={16}
          to={getIgdbUrl(titleSlug)}
          title={translate('ViewGameOnIgdb', { title })}
          aria-label={translate('ViewGameOnIgdb', { title })}
        />
      </div>
    </div>
  );
}

export default ImportGameSearchResult;
