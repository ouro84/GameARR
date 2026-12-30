import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useIsDownloadingContents } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { useGame } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import { CalendarItem } from 'typings/Calendar';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import CalendarEvent from './CalendarEvent';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEventGroup.module.css';

interface CalendarEventGroupProps {
  episodeIds: number[];
  gameId: number;
  events: CalendarItem[];
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEventGroup({
  episodeIds,
  gameId,
  events,
  onEventModalOpenToggle,
}: CalendarEventGroupProps) {
  const isDownloading = useIsDownloadingContents(episodeIds);
  const game = useGame(gameId)!;

  const { timeFormat } = useUiSettingsValues();

  const { showEpisodeInformation, fullColorEvents } = useCalendarOptions();

  const [isExpanded, setIsExpanded] = useState(false);
  const expandedContentId = useId();
  const toggleButtonId = useId();
  const restoreToggleFocus = useRef(false);

  const firstContent = events[0];
  const lastContent = events[events.length - 1];
  const releaseDate = firstContent.releaseDate;
  const startTime = moment(releaseDate);
  const endTime = moment(lastContent.releaseDate).add(game.runtime, 'minutes');
  const platformId = firstContent.platformId;

  const { allDownloaded, anyGrabbed, anyMonitored } = useMemo(() => {
    let files = 0;
    let grabbed = 0;
    let monitored = 0;

    events.forEach((event) => {
      if (event.contentFileId) {
        files++;
      }

      if (event.grabbed) {
        grabbed++;
      }

      if (game.monitored && event.monitored) {
        monitored++;
      }
    });

    return {
      allDownloaded: files === events.length,
      anyGrabbed: grabbed > 0,
      anyMonitored: monitored > 0,
    };
  }, [game, events]);

  const anyDownloading = isDownloading || anyGrabbed;

  const statusStyle = getStatusStyle(
    allDownloaded,
    anyDownloading,
    startTime,
    endTime,
    anyMonitored
  );
  const expandLabel = translate('CalendarExpandEpisodeGroup', {
    count: events.length,
    series: game.title,
    season: platformId,
    status: getCalendarStatusLabel(statusStyle),
  });
  const collapseLabel = translate('CalendarCollapseEpisodeGroup', {
    series: game.title,
    season: platformId,
  });

  const handleExpandPress = useCallback(() => {
    restoreToggleFocus.current = true;
    setIsExpanded((state) => !state);
  }, []);

  useEffect(() => {
    if (restoreToggleFocus.current) {
      document.getElementById(toggleButtonId)?.focus();
      restoreToggleFocus.current = false;
    }
  }, [isExpanded, toggleButtonId]);

  if (isExpanded) {
    return (
      <div>
        <div id={expandedContentId}>
          <ul className={styles.expandedEventList}>
            {events.map((event) => {
              return (
                <li key={event.id}>
                  <CalendarEvent
                    contentId={event.id}
                    {...event}
                    onEventModalOpenToggle={onEventModalOpenToggle}
                  />
                </li>
              );
            })}
          </ul>
        </div>

        <Link
          id={toggleButtonId}
          className={styles.collapseContainer}
          aria-label={collapseLabel}
          aria-expanded={true}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          <Icon name={icons.COLLAPSE} aria-hidden={true} />
        </Link>
      </div>
    );
  }

  return (
    <div
      className={classNames(
        styles.eventGroup,
        styles[statusStyle],
        fullColorEvents && 'fullColor'
      )}
    >
      <div id={expandedContentId} hidden={true} />

      <div className={styles.info}>
        <div className={styles.gameTitle}>{game.title}</div>

        <div
          className={classNames(
            styles.statusContainer,
            fullColorEvents && 'fullColor'
          )}
        >
          {anyDownloading ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.DOWNLOADING}
              title={translate('AnEpisodeIsDownloading')}
            />
          ) : null}
        </div>
      </div>

      <div className={styles.releaseDateInfo}>
        <div className={styles.releaseDate}>
          {formatTime(releaseDate, timeFormat)} -{' '}
          {formatTime(endTime.toISOString(), timeFormat, {
            includeMinuteZero: true,
          })}
        </div>

        {showEpisodeInformation ? (
          <div className={styles.contentInfo}>
            {platformId}x{padNumber(firstContent.contentNumber, 2)}-
            {padNumber(lastContent.contentNumber, 2)}
          </div>
        ) : (
          <Link
            id={toggleButtonId}
            className={styles.expandContainerInline}
            aria-label={expandLabel}
            aria-expanded={false}
            aria-controls={expandedContentId}
            onPress={handleExpandPress}
          >
            <Icon name={icons.EXPAND} aria-hidden={true} />
          </Link>
        )}
      </div>

      {showEpisodeInformation ? (
        <Link
          id={toggleButtonId}
          className={styles.expandContainer}
          aria-label={expandLabel}
          aria-expanded={false}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          &nbsp;
          <Icon name={icons.EXPAND} aria-hidden={true} />
          &nbsp;
        </Link>
      ) : null}
    </div>
  );
}

export default CalendarEventGroup;
