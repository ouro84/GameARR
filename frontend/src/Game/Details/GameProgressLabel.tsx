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

  return kinds.DANGER;
}

function getContentCountIcon(kind: Kind, contentCount: number) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    default:
      return contentCount === 0 ? icons.NOT_AIRED : icons.MISSING;
  }
}

interface GameProgressLabelProps {
  className: string;
  gameId: number;
  monitored: boolean;
  contentCount: number;
  contentFileCount: number;
}

function GameProgressLabel({
  className,
  gameId,
  monitored,
  contentCount,
  contentFileCount,
}: GameProgressLabelProps) {
  const queueDetails = useQueueDetailsForSeries(gameId);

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
      icon={getContentCountIcon(kind, contentCount)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default GameProgressLabel;
