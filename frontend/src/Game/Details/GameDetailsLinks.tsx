import React from 'react';
import ClipboardButton from 'Components/Link/ClipboardButton';
import Link from 'Components/Link/Link';
import Game from 'Game/Game';
import getIgdbUrl from 'Game/getIgdbUrl';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './GameDetailsLinks.module.css';

type GameDetailsLinksProps = Pick<Game, 'igdbId' | 'titleSlug'>;

function GameDetailsLinks({ igdbId, titleSlug }: GameDetailsLinksProps) {
  return (
    <div className={styles.links}>
      <div className={styles.linkBlock}>
        <Link className={styles.link} to={getIgdbUrl(titleSlug)}>
          IGDB
        </Link>

        <ClipboardButton
          className={styles.copyButton}
          value={`${igdbId}`}
          title={translate('CopyToClipboard')}
          kind={kinds.DEFAULT}
          size={sizes.SMALL}
          label={igdbId}
        />
      </div>
    </div>
  );
}

export default GameDetailsLinks;
