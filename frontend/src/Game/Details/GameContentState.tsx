import React from 'react';
import getQueueProgress from 'Activity/Queue/getQueueProgress';
import getQueueStatus from 'Activity/Queue/getQueueStatus';
import QueueStatusMessages from 'Activity/Queue/QueueStatusMessages';
import Icon, { IconKind, IconName } from 'Components/Icon';
import ProgressBar from 'Components/ProgressBar';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import Queue from 'typings/Queue';
import formatTimeSpan from 'Utilities/Date/formatTimeSpan';
import translate from 'Utilities/String/translate';
import { GameContent } from './getGamePorts';
import styles from './GamePorts.module.css';

interface StateDisplay {
  icon: IconName;
  kind?: IconKind;
  label: string;
  reason?: string;
}

function getStateDisplay({ content, state }: GameContent): StateDisplay {
  switch (state) {
    case 'downloading':
      return {
        icon: icons.DOWNLOADING,
        kind: kinds.PURPLE,
        label: translate('Downloading'),
      };
    case 'toUpgrade':
      return {
        icon: icons.UPGRADE,
        kind: kinds.WARNING,
        label: translate('ToUpgrade'),
        reason: translate('PreferenceCutoffNotMet'),
      };
    case 'downloaded':
      return {
        icon: icons.CHECK,
        kind: kinds.SUCCESS,
        label: translate('Downloaded'),
      };
    case 'unreleased':
      return content.releaseDate
        ? { icon: icons.NOT_AIRED, label: translate('Unreleased') }
        : { icon: icons.TBA, label: translate('Tba') };
    case 'missing':
      return {
        icon: icons.MISSING,
        kind: kinds.DANGER,
        label: translate('Missing'),
      };
    default:
      return {
        icon: icons.UNMONITORED,
        label: translate('Unmonitored'),
        reason: content.monitored ? translate('GameIsNotMonitored') : undefined,
      };
  }
}

function StateLabel({ icon, kind, label }: StateDisplay) {
  return (
    <span className={styles.state}>
      <Icon className={styles.stateIcon} name={icon} kind={kind} size={16} />
      {label}
    </span>
  );
}

function QueueState({ queueItem }: { queueItem: Queue }) {
  const { title, statusMessages = [], timeLeft, ...queueStatus } = queueItem;
  const {
    iconName,
    iconKind,
    title: label,
  } = getQueueStatus({ sourceTitle: title, ...queueStatus });
  const progress = getQueueProgress(queueItem);

  const stateLabel = (
    <StateLabel
      icon={iconName}
      kind={iconKind === kinds.DEFAULT ? kinds.PURPLE : iconKind}
      label={label}
    />
  );

  return (
    <>
      {statusMessages.length ? (
        <Popover
          anchor={stateLabel}
          title={label}
          body={<QueueStatusMessages statusMessages={statusMessages} />}
          position={tooltipPositions.BOTTOM}
        />
      ) : (
        stateLabel
      )}

      {progress === null ? null : (
        <div className={styles.progress}>
          <ProgressBar
            progress={progress}
            kind={kinds.PURPLE}
            size={sizes.SMALL}
          />

          <div className={styles.secondary}>
            {timeLeft
              ? translate('DownloadProgressTimeLeft', {
                  progress,
                  timeLeft: formatTimeSpan(timeLeft),
                })
              : `${progress}%`}
          </div>
        </div>
      )}
    </>
  );
}

function GameContentState({ item }: { item: GameContent }) {
  if (item.queueItem) {
    return (
      <div>
        <QueueState queueItem={item.queueItem} />
      </div>
    );
  }

  const display = getStateDisplay(item);

  return (
    <div>
      <StateLabel {...display} />

      {display.reason ? (
        <div className={styles.secondary}>{display.reason}</div>
      ) : null}
    </div>
  );
}

export default GameContentState;
