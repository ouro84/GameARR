import classNames from 'classnames';
import moment from 'moment-timezone';
import React, { useCallback, useState } from 'react';
import { useQueueItemForContent } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import CalendarEventQueueDetails from 'Calendar/Events/CalendarEventQueueDetails';
import getCalendarStatusLabel from 'Calendar/Events/getCalendarStatusLabel';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import ContentDetailsModal from 'Content/ContentDetailsModal';
import contentEntities from 'Content/contentEntities';
import { useContentFile } from 'ContentFile/ContentFileProvider';
import GamePoster from 'Game/GamePoster';
import { useGame } from 'Game/useGames';
import { icons, kinds } from 'Helpers/Props';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import styles from './AgendaEvent.module.css';

interface AgendaEventProps {
  id: number;
  gameId: number;
  contentFileId: number;
  title: string;
  platformId: number;
  contentNumber: number;
  releaseDate: string;
  monitored: boolean;
  hasFile: boolean;
  grabbed?: boolean;
}

function AgendaEvent(props: AgendaEventProps) {
  const {
    id,
    gameId,
    contentFileId,
    title,
    platformId,
    contentNumber,
    releaseDate,
    monitored,
    hasFile,
    grabbed,
  } = props;

  const game = useGame(gameId)!;
  const contentFile = useContentFile(contentFileId);
  const queueItem = useQueueItemForContent(id);
  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const { showCoverArt, showEpisodeInformation, showCutoffUnmetIcon } =
    useCalendarOptions();

  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);

  const startTime = moment(releaseDate);
  const endTime = moment(releaseDate).add(game.runtime, 'minutes');
  const downloading = !!(queueItem || grabbed);
  const isMonitored = game.monitored && monitored;
  const statusStyle = getStatusStyle(
    hasFile,
    downloading,
    startTime,
    endTime,
    isMonitored
  );
  const eventLabel = translate('CalendarOpenEpisodeDetails', {
    series: game.title,
    episode: `${platformId}x${padNumber(contentNumber, 2)}`,
    title,
    airDate: formatDateTime(releaseDate, longDateFormat, timeFormat),
    status: getCalendarStatusLabel(statusStyle),
  });

  const handlePress = useCallback(() => {
    setIsDetailsModalOpen(true);
  }, []);

  const handleDetailsModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, []);

  return (
    <div className={classNames(styles.event, styles[statusStyle])}>
      <Link
        className={styles.underlay}
        aria-label={eventLabel}
        onPress={handlePress}
      />

      {showCoverArt ? (
        <GamePoster
          className={styles.cover}
          images={game.images}
          title={game.title}
          lazy={false}
        />
      ) : null}

      <div className={styles.overlay}>
        <div className={classNames(styles.eventWrapper, styles[statusStyle])}>
          <div className={styles.time}>
            {formatTime(releaseDate, timeFormat)} -{' '}
            {formatTime(endTime.toISOString(), timeFormat, {
              includeMinuteZero: true,
            })}
          </div>

          <div className={styles.gameTitle}>{game.title}</div>

          {showEpisodeInformation ? (
            <div className={styles.portContentNumber}>
              {platformId}x{padNumber(contentNumber, 2)}
              <div className={styles.contentSeparator}> - </div>
            </div>
          ) : null}

          <div className={styles.contentTitle}>
            {showEpisodeInformation ? title : null}
          </div>

          {queueItem ? (
            <span className={styles.statusIcon}>
              <CalendarEventQueueDetails {...queueItem} />
            </span>
          ) : null}

          {!queueItem && grabbed ? (
            <Icon
              className={styles.statusIcon}
              name={icons.DOWNLOADING}
              title={translate('ContentIsDownloading')}
            />
          ) : null}

          {showCutoffUnmetIcon &&
          contentFile &&
          contentFile.qualityCutoffNotMet ? (
            <Icon
              className={styles.statusIcon}
              name={icons.CUTOFF_NOT_MET}
              kind={kinds.WARNING}
              title={translate('QualityCutoffNotMet')}
            />
          ) : null}
        </div>
      </div>

      <ContentDetailsModal
        isOpen={isDetailsModalOpen}
        contentId={id}
        contentEntity={contentEntities.CALENDAR}
        gameId={game.id}
        contentTitle={title}
        onModalClose={handleDetailsModalClose}
      />
    </div>
  );
}

export default AgendaEvent;
