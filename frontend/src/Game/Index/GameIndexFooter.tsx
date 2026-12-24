import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import { useGameIndex } from 'Game/useGames';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './GameIndexFooter.module.css';

export default function GameIndexFooter() {
  const { data: games } = useGameIndex();
  const count = games.length;
  let contents = 0;
  let contentFiles = 0;
  let ended = 0;
  let continuing = 0;
  let monitored = 0;
  let totalFileSize = 0;

  games.forEach((s) => {
    const {
      statistics = { contentCount: 0, contentFileCount: 0, sizeOnDisk: 0 },
    } = s;

    const {
      contentCount = 0,
      contentFileCount = 0,
      sizeOnDisk = 0,
    } = statistics;

    contents += contentCount;
    contentFiles += contentFileCount;

    if (s.status === 'ended') {
      ended++;
    } else {
      continuing++;
    }

    if (s.monitored) {
      monitored++;
    }

    totalFileSize += sizeOnDisk;
  });

  return (
    <div className={styles.footer}>
      <div>
        <div className={styles.legendItem}>
          <div className={styles.continuing} />
          <div>{translate('SeriesIndexFooterContinuing')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.ended} />
          <div>{translate('SeriesIndexFooterEnded')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingMonitored} />
          <div>{translate('SeriesIndexFooterMissingMonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.missingUnmonitored} />
          <div>{translate('SeriesIndexFooterMissingUnmonitored')}</div>
        </div>

        <div className={styles.legendItem}>
          <div className={styles.downloading} />
          <div>{translate('SeriesIndexFooterDownloading')}</div>
        </div>
      </div>

      <div className={styles.statistics}>
        <DescriptionList>
          <DescriptionListItem title={translate('Series')} data={count} />

          <DescriptionListItem title={translate('Ended')} data={ended} />

          <DescriptionListItem
            title={translate('Continuing')}
            data={continuing}
          />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('Monitored')}
            data={monitored}
          />

          <DescriptionListItem
            title={translate('Unmonitored')}
            data={count - monitored}
          />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem title={translate('Episodes')} data={contents} />

          <DescriptionListItem title={translate('Files')} data={contentFiles} />
        </DescriptionList>

        <DescriptionList>
          <DescriptionListItem
            title={translate('TotalFileSize')}
            data={formatBytes(totalFileSize)}
          />
        </DescriptionList>
      </div>
    </div>
  );
}
