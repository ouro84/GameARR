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
        {games.map(({ title, path, statistics = {} }) => {
          const { contentFileCount = 0, sizeOnDisk = 0 } = statistics;

          return (
            <li key={title}>
              <span>{title}</span>

              {showFileDetails ? (
                <span>
                  <span className={styles.pathContainer}>
                    -<span className={styles.path}>{path}</span>
                  </span>

                  {contentFileCount ? (
                    <span className={styles.statistics}>
                      (
                      {translate('DeleteSeriesFolderEpisodeCount', {
                        episodeFileCount: contentFileCount,
                        size: formatBytes(sizeOnDisk),
                      })}
                      )
                    </span>
                  ) : null}
                </span>
              ) : null}
            </li>
          );
        })}
      </ul>

      {showFileDetails && totalContentFileCount ? (
        <div className={styles.deleteFilesMessage}>
          {translate('DeleteSeriesFolderEpisodeCount', {
            episodeFileCount: totalContentFileCount,
            size: formatBytes(totalSizeOnDisk),
          })}
        </div>
      ) : null}
    </>
  );
}

export default GameDeleteList;
