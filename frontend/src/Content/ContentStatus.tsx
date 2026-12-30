import React from 'react';
import { useQueueItemForContent } from 'Activity/Queue/Details/QueueDetailsProvider';
import QueueDetails from 'Activity/Queue/QueueDetails';
import Icon from 'Components/Icon';
import ProgressBar from 'Components/ProgressBar';
import StatusIndicator from 'Components/StatusIndicator';
import useContent, { ContentEntity } from 'Content/useContent';
import { useContentFile } from 'ContentFile/ContentFileProvider';
import { icons, kinds, sizes } from 'Helpers/Props';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import ContentQuality from './ContentQuality';
import styles from './ContentStatus.module.css';

interface ContentStatusProps {
  contentId: number;
  contentEntity?: ContentEntity;
  contentFileId: number | undefined;
}

function ContentStatus({
  contentId,
  contentEntity = 'contents',
  contentFileId,
}: ContentStatusProps) {
  const content = useContent(contentId, contentEntity);
  const queueItem = useQueueItemForContent(contentId);
  const contentFile = useContentFile(contentFileId);

  const { releaseDate, grabbed, monitored } = content || {};
  const hasContentFile = !!contentFile;
  const isQueued = !!queueItem;
  const hasAired = isBefore(releaseDate);

  if (!content) {
    return null;
  }

  if (isQueued) {
    const { sizeLeft, size } = queueItem;

    const progress = size ? 100 - (sizeLeft / size) * 100 : 0;

    return (
      <StatusIndicator
        className={styles.center}
        label={translate('ContentIsDownloading')}
      >
        <QueueDetails
          {...queueItem}
          progressBar={
            <ProgressBar
              progress={progress}
              kind={kinds.PURPLE}
              size={sizes.MEDIUM}
            />
          }
        />
      </StatusIndicator>
    );
  }

  if (grabbed) {
    const label = translate('ContentIsDownloading');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.DOWNLOADING} />
      </StatusIndicator>
    );
  }

  if (hasContentFile) {
    const quality = contentFile.quality;
    const isCutoffNotMet = contentFile.qualityCutoffNotMet;
    const label = translate('ContentDownloaded');

    return (
      <StatusIndicator className={styles.center} label={label}>
        <ContentQuality
          quality={quality}
          size={contentFile.size}
          isCutoffNotMet={isCutoffNotMet}
          title={label}
        />
      </StatusIndicator>
    );
  }

  if (!releaseDate) {
    const label = translate('Tba');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.TBA} />
      </StatusIndicator>
    );
  }

  if (!monitored) {
    const label = translate('ContentIsNotMonitored');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MONITORED} kind={kinds.DISABLED} />
      </StatusIndicator>
    );
  }

  if (hasAired) {
    const label = translate('ContentMissingFromDisk');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MISSING} />
      </StatusIndicator>
    );
  }

  const label = translate('ContentIsNotReleased');

  return (
    <StatusIndicator className={styles.center} label={label} title={label}>
      <Icon name={icons.NOT_AIRED} />
    </StatusIndicator>
  );
}

export default ContentStatus;
