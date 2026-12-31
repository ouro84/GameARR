import React from 'react';
import Game from 'Game/Game';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';

interface GameDeleteListStyles {
  pathContainer: string;
  path: string;
  statistics: string;
  deleteFilesMessage: string;
}

interface GameDeleteListProps {
  games: Game[];
  showFileDetails: boolean;
  totalContentFileCount: number;
  totalSizeOnDisk: number;
  styles: GameDeleteListStyles;
}

function GameDeleteList({
  games,
  showFileDetails,
  totalContentFileCount,
  totalSizeOnDisk,
  styles,
}: GameDeleteListProps) {
  return (
    <>
      <ul>
        {games.map(({ id, title, path, statistics = {} }) => {
          const { contentFileCount = 0, sizeOnDisk = 0 } = statistics;

          return (
            <li key={id}>
              <span>{title}</span>

              {showFileDetails ? (
                <span>
                  <span className={styles.pathContainer}>
                    -<span className={styles.path}>{path}</span>
                  </span>

                  <span className={styles.statistics}>
                    (
                    {translate('DeleteGamesContentCount', {
                      contentFileCount,
                      size: formatBytes(sizeOnDisk),
                    })}
                    )
                  </span>
                </span>
              ) : null}
            </li>
          );
        })}
      </ul>

      {showFileDetails ? (
        <>
          <div className={styles.deleteFilesMessage}>
            {translate('DeleteGamesContentCount', {
              contentFileCount: totalContentFileCount,
              size: formatBytes(totalSizeOnDisk),
            })}
          </div>

          <div>{translate('DeleteGamesKeepsFolders')}</div>
        </>
      ) : null}
    </>
  );
}

export default GameDeleteList;
