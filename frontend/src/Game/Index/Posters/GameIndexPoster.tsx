import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import DeleteGameModal from 'Game/Delete/DeleteGameModal';
import EditGameModal from 'Game/Edit/EditGameModal';
import { GameStatus, Statistics } from 'Game/Game';
import { ShowStatusMode, useGamePosterOptions } from 'Game/gameOptionsStore';
import GamePoster from 'Game/GamePoster';
import GameIndexActions from 'Game/Index/GameIndexActions';
import GameIndexTags from 'Game/Index/GameIndexTags';
import GameIndexProgressBar from 'Game/Index/ProgressBar/GameIndexProgressBar';
import GameIndexPosterSelect from 'Game/Index/Select/GameIndexPosterSelect';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import useGameIndexItem from '../useGameIndexItem';
import GameIndexPosterInfo from './GameIndexPosterInfo';
import styles from './GameIndexPoster.module.css';

interface GameIndexPosterProps {
  gameId: number;
  sortKey: string;
  isSelectMode: boolean;
  posterWidth: number;
  posterHeight: number;
}

function getStatusBadge(status: GameStatus, showStatuses: ShowStatusMode[]) {
  if (status === 'deleted' && showStatuses.includes('deleted')) {
    return { label: translate('Deleted'), statusClass: styles.deleted };
  }

  if (status === 'continuing' && showStatuses.includes('continuing')) {
    return { label: translate('Continuing'), statusClass: styles.continuing };
  }

  if (status === 'upcoming' && showStatuses.includes('upcoming')) {
    return { label: translate('Upcoming'), statusClass: styles.upcoming };
  }

  if (status === 'ended' && showStatuses.includes('ended')) {
    return { label: translate('Ended'), statusClass: styles.ended };
  }

  return null;
}

function GameIndexPoster(props: GameIndexPosterProps) {
  const { gameId, sortKey, isSelectMode, posterWidth, posterHeight } = props;

  const { game, qualityProfile, isRefreshingGame, isSearchingGame } =
    useGameIndexItem(gameId);

  const {
    detailedProgressBar,
    showTitle,
    showMonitored,
    showQualityProfile,
    showTags,
    showSearchAction,
    showStatuses,
  } = useGamePosterOptions();

  const { showRelativeDates, shortDateFormat, longDateFormat, timeFormat } =
    useUiSettingsValues();

  const executeCommand = useExecuteCommand();
  const [hasPosterError, setHasPosterError] = useState(false);
  const [isEditGameModalOpen, setIsEditGameModalOpen] = useState(false);
  const [isDeleteGameModalOpen, setIsDeleteGameModalOpen] = useState(false);

  const onRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshSeries,
      gameIds: [gameId],
    });
  }, [gameId, executeCommand]);

  const onSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.GameSearch,
      gameId,
    });
  }, [gameId, executeCommand]);

  const onPosterLoadError = useCallback(() => {
    setHasPosterError(true);
  }, [setHasPosterError]);

  const onPosterLoad = useCallback(() => {
    setHasPosterError(false);
  }, [setHasPosterError]);

  const onEditGamePress = useCallback(() => {
    setIsEditGameModalOpen(true);
  }, [setIsEditGameModalOpen]);

  const onEditGameModalClose = useCallback(() => {
    setIsEditGameModalOpen(false);
  }, [setIsEditGameModalOpen]);

  const onDeleteGamePress = useCallback(() => {
    setIsEditGameModalOpen(false);
    setIsDeleteGameModalOpen(true);
  }, [setIsDeleteGameModalOpen]);

  const onDeleteGameModalClose = useCallback(() => {
    setIsDeleteGameModalOpen(false);
  }, [setIsDeleteGameModalOpen]);

  if (!game) {
    return null;
  }

  const {
    title,
    monitored,
    status,
    path,
    titleSlug,
    originalCountry,
    originalLanguage,
    network,
    nextAiring,
    previousAiring,
    added,
    statistics = {} as Statistics,
    images,
    ratings,
    tags,
  } = game;

  const {
    portCount = 0,
    contentCount = 0,
    contentFileCount = 0,
    totalContentCount = 0,
    sizeOnDisk = 0,
  } = statistics;

  const link = getSeriesPath({ id: gameId, titleSlug });

  const elementStyle = {
    width: `${posterWidth}px`,
    height: `${posterHeight}px`,
  };

  const statusBadge = getStatusBadge(status, showStatuses);

  const monitoredLabel = monitored
    ? translate('Monitored')
    : translate('Unmonitored');

  return (
    <div className={styles.content}>
      <div className={styles.posterContainer} title={title}>
        {isSelectMode ? (
          <GameIndexPosterSelect gameId={gameId} titleSlug={titleSlug} />
        ) : null}

        <div className={styles.controls}>
          <GameIndexActions
            title={title}
            className={styles.action}
            showSearchAction={showSearchAction}
            isRefreshingGame={isRefreshingGame}
            isSearchingGame={isSearchingGame}
            tabIndex={-1}
            onRefreshPress={onRefreshPress}
            onSearchPress={onSearchPress}
            onEditGamePress={onEditGamePress}
          />
        </div>

        {statusBadge ? (
          <div
            className={classNames(styles.status, statusBadge.statusClass)}
            title={statusBadge.label}
          >
            <span className={styles.statusLabel}>{statusBadge.label}</span>
          </div>
        ) : null}

        <Link className={styles.link} style={elementStyle} to={link}>
          <GamePoster
            style={elementStyle}
            images={images}
            size={250}
            lazy={false}
            overflow={true}
            title={title}
            onError={onPosterLoadError}
            onLoad={onPosterLoad}
          />

          {hasPosterError ? (
            <div className={styles.overlayTitle}>{title}</div>
          ) : null}
        </Link>
      </div>

      <GameIndexProgressBar
        gameId={gameId}
        monitored={monitored}
        status={status}
        contentCount={contentCount}
        contentFileCount={contentFileCount}
        totalContentCount={totalContentCount}
        width={posterWidth}
        detailedProgressBar={detailedProgressBar}
        isStandalone={false}
      />

      {showTitle ? (
        <div className={styles.title} title={title}>
          {title}
        </div>
      ) : null}

      {showMonitored || (showQualityProfile && !!qualityProfile?.name) ? (
        <div className={styles.meta}>
          {showMonitored ? monitoredLabel : null}

          {showMonitored && showQualityProfile && !!qualityProfile?.name ? (
            <span className={styles.metaSep}> · </span>
          ) : null}
          {showQualityProfile && !!qualityProfile?.name
            ? qualityProfile.name
            : null}
        </div>
      ) : null}

      {nextAiring ? (
        <div
          className={styles.nextAiring}
          title={`${translate('NextAiring')}: ${formatDateTime(
            nextAiring,
            longDateFormat,
            timeFormat
          )}`}
        >
          {getRelativeDate({
            date: nextAiring,
            shortDateFormat,
            showRelativeDates,
            timeFormat,
            timeForToday: true,
          })}
        </div>
      ) : null}

      {showTags && tags.length ? (
        <div className={styles.tags}>
          <GameIndexTags tags={tags} />
        </div>
      ) : null}

      <GameIndexPosterInfo
        originalCountry={originalCountry}
        originalLanguage={originalLanguage}
        network={network}
        previousAiring={previousAiring}
        added={added}
        portCount={portCount}
        sizeOnDisk={sizeOnDisk}
        path={path}
        qualityProfile={qualityProfile}
        showQualityProfile={showQualityProfile}
        showRelativeDates={showRelativeDates}
        sortKey={sortKey}
        shortDateFormat={shortDateFormat}
        longDateFormat={longDateFormat}
        timeFormat={timeFormat}
        tags={tags}
        showTags={showTags}
        ratings={ratings}
      />

      <EditGameModal
        isOpen={isEditGameModalOpen}
        gameId={gameId}
        onModalClose={onEditGameModalClose}
        onDeleteGamePress={onDeleteGamePress}
      />

      <DeleteGameModal
        isOpen={isDeleteGameModalOpen}
        gameId={gameId}
        onModalClose={onDeleteGameModalClose}
      />
    </div>
  );
}

export default GameIndexPoster;
