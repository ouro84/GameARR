import React from 'react';
import { useQueueDetailsForSeries } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Kind } from 'Helpers/Props/kinds';

function getContentCountKind(
  monitored: boolean,
  contentFileCount: number,
  contentCount: number,
  isDownloading: boolean
) {
  if (isDownloading) {
    return kinds.PURPLE;
  }

  if (contentFileCount === contentCount && contentCount > 0) {
    return kinds.SUCCESS;
  }

  if (!monitored) {
    return kinds.WARNING;
  }

  if (contentCount === 0) {
    return kinds.DEFAULT;
  }

  return kinds.DANGER;
}

function getContentCountIcon(kind: Kind) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    case kinds.DEFAULT:
      return icons.NOT_AIRED;
    default:
      return icons.MISSING;
  }
}

interface PortProgressLabelProps {
  className: string;
  gameId: number;
  platformId: number;
  monitored: boolean;
  contentCount: number;
  contentFileCount: number;
}

function PortProgressLabel({
  className,
  gameId,
  platformId,
  monitored,
  contentCount,
  contentFileCount,
}: PortProgressLabelProps) {
  const queueDetails = useQueueDetailsForSeries(gameId, platformId);

  const newDownloads = queueDetails.count - queueDetails.episodesWithFiles;
  const text = newDownloads
    ? `${contentFileCount} + ${newDownloads} / ${contentCount}`
    : `${contentFileCount} / ${contentCount}`;

  const kind = getContentCountKind(
    monitored,
    contentFileCount,
    contentCount,
    queueDetails.count > 0
  );

  return (
    <Label
      className={className}
      kind={kind}
      size={sizes.LARGE}
      icon={getContentCountIcon(kind)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default PortProgressLabel;
