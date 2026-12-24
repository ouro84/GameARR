import classNames from 'classnames';
import React, { useCallback, useMemo, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import DeleteGameModal from 'Game/Delete/DeleteGameModal';
import EditGameModal from 'Game/Edit/EditGameModal';
import { GameStatus, Statistics } from 'Game/Game';
import { useGameOverviewOptions } from 'Game/gameOptionsStore';
import GamePoster from 'Game/GamePoster';
import GameIndexActions from 'Game/Index/GameIndexActions';
import GameIndexProgressBar from 'Game/Index/ProgressBar/GameIndexProgressBar';
import GameIndexPosterSelect from 'Game/Index/Select/GameIndexPosterSelect';
import useMeasure from 'Helpers/Hooks/useMeasure';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import useGameIndexItem from '../useGameIndexItem';
import GameIndexOverviewInfo from './GameIndexOverviewInfo';
import { ROW_BORDER, ROW_VERTICAL_PADDING } from './overviewLayout';
import styles from './GameIndexOverview.module.css';

// Mirrors .synopsis font-size/line-height in GameIndexOverview.css.
const SYNOPSIS_FONT_SIZE = 13.5;
const SYNOPSIS_LINE_HEIGHT = 1.6;

const TITLE_HEIGHT = 38;
const CHIP_STRIP_HEIGHT = 28;

interface GameIndexOverviewProps {
  gameId: number;
  sortKey: string;
  posterWidth: number;
  posterHeight: number;
  rowHeight: number;
  isSelectMode: boolean;
}

function getStatusBadge(status: GameStatus) {
  switch (status) {
    case 'deleted':
      return { label: translate('Deleted'), statusClass: styles.deleted };
    case 'continuing':
      return { label: translate('Continuing'), statusClass: styles.continuing };
    case 'upcoming':
      return { label: translate('Upcoming'), statusClass: styles.upcoming };
    case 'ended':
      return { label: translate('Ended'), statusClass: styles.ended };
    default:
      return null;
  }
}

function GameIndexOverview(props: GameIndexOverviewProps) {
  const {
    gameId,
    sortKey,
    posterWidth,
    posterHeight,
    rowHeight,
    isSelectMode,
  } = props;

  const { game, qualityProfile, isRefreshingGame, isSearchingGame } =
    useGameIndexItem(gameId);

  const overviewOptions = useGameOverviewOptions();

  const executeCommand = useExecuteCommand();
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

  const contentHeight = useMemo(() => {
    return rowHeight - (ROW_VERTICAL_PADDING * 2 + ROW_BORDER);
  }, [rowHeight]);

  const [chipStripRef, chipStripBounds] = useMeasure();
  const chipStripHeight = chipStripBounds.height || CHIP_STRIP_HEIGHT;

  const synopsisLines = Math.max(
    1,
    Math.floor(
      (contentHeight - TITLE_HEIGHT - chipStripHeight) /
        (SYNOPSIS_FONT_SIZE * SYNOPSIS_LINE_HEIGHT)
    )
  );

  if (!game) {
    return null;
  }

  const {
    title,
    monitored,
    status,
    path,
    titleSlug,
    nextAiring,
    previousAiring,
    added,
    overview,
    statistics = {} as Statistics,
    images,
    tags,
    network,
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

  const statusBadge = getStatusBadge(status);

  return (
    <div>
      <div className={styles.content}>
        <div className={styles.poster}>
          <div className={styles.posterContainer}>
            {isSelectMode ? (
              <GameIndexPosterSelect gameId={gameId} titleSlug={titleSlug} />
            ) : null}

            {statusBadge ? (
              <div
                className={classNames(
                  styles.statusPill,
                  statusBadge.statusClass
                )}
              >
                <span className={styles.statusLabel}>{statusBadge.label}</span>
              </div>
            ) : null}

            <Link className={styles.link} style={elementStyle} to={link}>
              <GamePoster
                className={styles.posterImage}
                style={elementStyle}
                images={images}
                size={250}
                lazy={false}
                overflow={true}
                title={title}
              />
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
            detailedProgressBar={overviewOptions.detailedProgressBar}
            isStandalone={false}
          />
        </div>

        <div className={styles.info} style={{ maxHeight: contentHeight }}>
          <div className={styles.titleRow}>
            <Link className={styles.title} to={link}>
              {title}
            </Link>

            <div className={styles.actions}>
              <GameIndexActions
                title={title}
                className={styles.action}
                showSearchAction={overviewOptions.showSearchAction}
                isRefreshingGame={isRefreshingGame}
                isSearchingGame={isSearchingGame}
                onRefreshPress={onRefreshPress}
                onSearchPress={onSearchPress}
                onEditGamePress={onEditGamePress}
              />
            </div>
          </div>

          <Link
            className={styles.synopsis}
            to={link}
            style={{ WebkitLineClamp: synopsisLines }}
          >
            {overview}
          </Link>

          <GameIndexOverviewInfo
            ref={chipStripRef}
            monitored={monitored}
            network={network}
            nextAiring={nextAiring}
            previousAiring={previousAiring}
            added={added}
            portCount={portCount}
            qualityProfile={qualityProfile}
            sizeOnDisk={sizeOnDisk}
            path={path}
            sortKey={sortKey}
            showNetwork={overviewOptions.showNetwork}
            showMonitored={overviewOptions.showMonitored}
            showQualityProfile={overviewOptions.showQualityProfile}
            showPreviousAiring={overviewOptions.showPreviousAiring}
            showAdded={overviewOptions.showAdded}
            showSeasonCount={overviewOptions.showSeasonCount}
            showPath={overviewOptions.showPath}
            showSizeOnDisk={overviewOptions.showSizeOnDisk}
            showTags={overviewOptions.showTags}
            tags={tags}
          />
        </div>
      </div>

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

export default GameIndexOverview;
