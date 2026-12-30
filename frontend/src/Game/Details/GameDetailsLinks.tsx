import React, { useMemo } from 'react';
import ClipboardButton from 'Components/Link/ClipboardButton';
import Link from 'Components/Link/Link';
import Game from 'Game/Game';
import getIgdbUrl from 'Game/getIgdbUrl';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './GameDetailsLinks.module.css';

type GameDetailsLinksProps = Pick<
  Game,
  'igdbId' | 'titleSlug' | 'tvMazeId' | 'imdbId' | 'tmdbId'
>;

interface GameDetailsLink {
  externalId?: string | number;
  name: string;
  url: string;
}

function GameDetailsLinks(props: GameDetailsLinksProps) {
  const { igdbId, titleSlug, tvMazeId, imdbId, tmdbId } = props;

  const links = useMemo(() => {
    const validLinks: GameDetailsLink[] = [];

    if (igdbId) {
      validLinks.push({
        externalId: igdbId,
        name: 'IGDB',
        url: getIgdbUrl(titleSlug),
      });
    }

    if (tvMazeId) {
      validLinks.push({
        externalId: tvMazeId,
        name: 'TVmaze',
        url: `https://www.tvmaze.com/shows/${tvMazeId}/_`,
      });
    }

    if (imdbId) {
      validLinks.push(
        {
          externalId: imdbId,
          name: 'IMDb',
          url: `https://imdb.com/title/${imdbId}/`,
        },
        {
          name: 'Trakt',
          url: `https://trakt.tv/shows/${imdbId}`,
        },
        {
          name: 'MDBList',
          url: `https://mdblist.com/show/${imdbId}`,
        }
      );
    }

    if (tmdbId) {
      validLinks.push({
        externalId: tmdbId,
        name: 'TMDB',
        url: `https://www.themoviedb.org/tv/${tmdbId}`,
      });
    }

    return validLinks.sort(
      (a, b) => Number(!a.externalId) - Number(!b.externalId)
    );
  }, [igdbId, titleSlug, tvMazeId, imdbId, tmdbId]);

  return (
    <div className={styles.links}>
      {links.map((link) => (
        <div key={link.name} className={styles.linkBlock}>
          <Link className={styles.link} to={link.url}>
            {link.name}
          </Link>

          {link.externalId ? (
            <ClipboardButton
              className={styles.copyButton}
              value={`${link.externalId}`}
              title={translate('CopyToClipboard')}
              kind={kinds.DEFAULT}
              size={sizes.SMALL}
              label={link.externalId}
            />
          ) : null}
        </div>
      ))}
    </div>
  );
}

export default GameDetailsLinks;
