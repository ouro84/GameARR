import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import HeartRating from 'Components/HeartRating';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import MetadataAttribution from 'Components/MetadataAttribution';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import Tooltip from 'Components/Tooltip/Tooltip';
import useEpisodes from 'Episode/useEpisodes';
import useEpisodeFiles from 'EpisodeFile/useEpisodeFiles';
import DeleteGameModal from 'Game/Delete/DeleteGameModal';
import EditGameModal from 'Game/Edit/EditGameModal';
import { GameStatus, Image, Statistics } from 'Game/Game';
import GameGenres from 'Game/GameGenres';
import GamePoster from 'Game/GamePoster';
import { getGameStatusDetails } from 'Game/GameStatus';
import GameHistoryModal from 'Game/History/GameHistoryModal';
import MonitoringOptionsModal from 'Game/MonitoringOptions/MonitoringOptionsModal';
import { useGame, useGameIndex, useToggleGameMonitored } from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageEpisodesOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import useCountryName from 'Internationalization/useCountryName';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import formatBytes from 'Utilities/Number/formatBytes';
import {
  registerPagePopulator,
  unregisterPagePopulator,
} from 'Utilities/pagePopulator';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import toggleSelected from 'Utilities/Table/toggleSelected';
import GameDetailsLinks from './GameDetailsLinks';
import GameDetailsPath from './GameDetailsPath';
import GameDetailsPort from './GameDetailsPort';
import GameDetailsProvider from './GameDetailsProvider';
import GameProgressLabel from './GameProgressLabel';
import GameTags from './GameTags';
import styles from './GameDetails.module.css';

function getFanartUrl(images: Image[]) {
  return images.find((image) => image.coverType === 'fanart')?.url;
}

function getDateYear(date: string) {
  return moment.utc(date).format('YYYY');
}

function getRunningYears(
  status: GameStatus,
  year: number,
  lastAired: string | undefined
) {
  if (year === 0) {
    return null;
  }

  return status === 'ended' && lastAired
    ? `${year}-${getDateYear(lastAired)}`
    : `${year}-`;
}

interface ExpandedState {
  allExpanded: boolean;
  allCollapsed: boolean;
  ports: Record<number, boolean>;
}

interface GameDetailsProps {
  gameId: number;
}

function GameDetails({ gameId }: GameDetailsProps) {
  const executeCommand = useExecuteCommand();

  const game = useGame(gameId);
  const { toggleGameMonitored, isTogglingGameMonitored } =
    useToggleGameMonitored(gameId);
  const { data: allGames } = useGameIndex();

  const monitored = game?.monitored ?? false;

  const {
    isFetching: isContentsFetching,
    isFetched: isContentsFetched,
    error: contentsError,
    data,
    refetch: refetchContents,
  } = useEpisodes({ gameId });

  const { hasContents, hasMonitoredContents } = useMemo(() => {
    return {
      hasContents: data.length > 0,
      hasMonitoredContents: data.some((e) => e.monitored),
    };
  }, [data]);

  const {
    isFetching: isContentFilesFetching,
    isFetched: isContentFilesFetched,
    error: contentFilesError,
    hasEpisodeFiles,
    refetch: refetchContentFiles,
  } = useEpisodeFiles({ gameId });

  const { data: commands } = useCommands();

  const { isRefreshing, isRenaming, isSearching } = useMemo(() => {
    const gameRefreshingCommand = findCommand(commands, {
      name: CommandNames.RefreshSeries,
    });

    const isGameRefreshingCommandExecuting = isCommandExecuting(
      gameRefreshingCommand
    );

    const allGamesRefreshing =
      isGameRefreshingCommandExecuting &&
      gameRefreshingCommand &&
      (!('gameIds' in gameRefreshingCommand.body) ||
        gameRefreshingCommand.body.gameIds.length === 0);

    const isGameRefreshing =
      isGameRefreshingCommandExecuting &&
      gameRefreshingCommand &&
      'gameIds' in gameRefreshingCommand.body &&
      gameRefreshingCommand.body.gameIds.includes(gameId);

    const isSearchingExecuting = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.GameSearch,
        gameId,
      })
    );

    const isRenamingFiles = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.RenameFiles,
        gameId,
      })
    );

    const isRenamingGameCommand = findCommand(commands, {
      name: CommandNames.RenameGames,
    });

    const isRenamingGame =
      isCommandExecuting(isRenamingGameCommand) &&
      isRenamingGameCommand &&
      'gameIds' in isRenamingGameCommand.body &&
      isRenamingGameCommand.body.gameIds.includes(gameId);

    return {
      isRefreshing: isGameRefreshing || allGamesRefreshing,
      isRenaming: isRenamingFiles || isRenamingGame,
      isSearching: isSearchingExecuting,
    };
  }, [gameId, commands]);

  const { nextGame, previousGame } = useMemo(() => {
    const gameIndex = allGames.findIndex((game) => game.id === gameId);

    if (gameIndex === -1) {
      return {
        nextGame: undefined,
        previousGame: undefined,
      };
    }

    const nextGame = allGames[gameIndex + 1] ?? allGames[0];
    const previousGame =
      allGames[gameIndex - 1] ?? allGames[allGames.length - 1];

    return {
      nextGame: {
        id: nextGame.id,
        title: nextGame.title,
        titleSlug: nextGame.titleSlug,
      },
      previousGame: {
        id: previousGame.id,
        title: previousGame.title,
        titleSlug: previousGame.titleSlug,
      },
    };
  }, [gameId, allGames]);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isManageContentsOpen, setIsManageContentsOpen] = useState(false);
  const [isEditGameModalOpen, setIsEditGameModalOpen] = useState(false);
  const [isDeleteGameModalOpen, setIsDeleteGameModalOpen] = useState(false);
  const [isOverviewExpanded, setIsOverviewExpanded] = useState(false);

  const handleToggleOverview = useCallback(() => {
    setIsOverviewExpanded((value) => !value);
  }, []);
  const [isGameHistoryModalOpen, setIsGameHistoryModalOpen] = useState(false);
  const [isMonitorOptionsModalOpen, setIsMonitorOptionsModalOpen] =
    useState(false);
  const [expandedState, setExpandedState] = useState<ExpandedState>({
    allExpanded: false,
    allCollapsed: false,
    ports: {},
  });
  const wasRefreshing = usePrevious(isRefreshing);
  const wasRenaming = usePrevious(isRenaming);

  const handleOrganizePress = useCallback(() => {
    setIsOrganizeModalOpen(true);
  }, []);

  const handleOrganizeModalClose = useCallback(() => {
    setIsOrganizeModalOpen(false);
  }, []);

  const handleManageContentsPress = useCallback(() => {
    setIsManageContentsOpen(true);
  }, []);

  const handleManageContentsModalClose = useCallback(() => {
    setIsManageContentsOpen(false);
  }, []);

  const handleEditGamePress = useCallback(() => {
    setIsEditGameModalOpen(true);
  }, []);

  const handleEditGameModalClose = useCallback(() => {
    setIsEditGameModalOpen(false);
  }, []);

  const handleDeleteGamePress = useCallback(() => {
    setIsEditGameModalOpen(false);
    setIsDeleteGameModalOpen(true);
  }, []);

  const handleDeleteGameModalClose = useCallback(() => {
    setIsDeleteGameModalOpen(false);
  }, []);

  const handleGameHistoryPress = useCallback(() => {
    setIsGameHistoryModalOpen(true);
  }, []);

  const handleGameHistoryModalClose = useCallback(() => {
    setIsGameHistoryModalOpen(false);
  }, []);

  const handleMonitorOptionsPress = useCallback(() => {
    setIsMonitorOptionsModalOpen(true);
  }, []);

  const handleMonitorOptionsClose = useCallback(() => {
    setIsMonitorOptionsModalOpen(false);
  }, []);

  const handleExpandAllPress = useCallback(() => {
    const expandAll = !expandedState.allExpanded;

    const newPorts = Object.keys(expandedState.ports).reduce<
      Record<number | string, boolean>
    >((acc, item) => {
      acc[item] = expandAll;
      return acc;
    }, {});

    setExpandedState({
      allExpanded: expandAll,
      allCollapsed: !expandAll,
      ports: newPorts,
    });
  }, [expandedState]);

  const handleExpandPress = useCallback(
    (platformId: number, isExpanded: boolean) => {
      setExpandedState((state) => {
        const { allExpanded, allCollapsed } = state;

        const convertedState = {
          allSelected: allExpanded,
          allUnselected: allCollapsed,
          selectedState: state.ports,
          lastToggled: null,
        };

        const newState = toggleSelected(
          convertedState,
          [],
          platformId,
          isExpanded,
          false
        );

        return {
          allExpanded: newState.allSelected,
          allCollapsed: newState.allUnselected,
          ports: newState.selectedState,
        };
      });
    },
    []
  );

  const handleMonitorToggle = useCallback(() => {
    toggleGameMonitored({
      monitored: !monitored,
    });
  }, [toggleGameMonitored, monitored]);

  const handleRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshSeries,
      gameId,
    });
  }, [gameId, executeCommand]);

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.GameSearch,
      gameId,
    });
  }, [gameId, executeCommand]);

  const populate = useCallback(() => {
    refetchContents();
    refetchContentFiles();
  }, [refetchContents, refetchContentFiles]);

  const originalCountryName = useCountryName(game?.originalCountry);

  useEffect(() => {
    populate();
  }, [populate]);

  useEffect(() => {
    registerPagePopulator(populate, ['seriesUpdated']);

    return () => {
      unregisterPagePopulator(populate);
    };
  }, [populate]);

  useEffect(() => {
    if ((!isRefreshing && wasRefreshing) || (!isRenaming && wasRenaming)) {
      populate();
    }
  }, [isRefreshing, wasRefreshing, isRenaming, wasRenaming, populate]);

  const overviewRef = useRef<HTMLParagraphElement>(null);
  const [isOverviewClamped, setIsOverviewClamped] = useState(false);

  useLayoutEffect(() => {
    const element = overviewRef.current;

    if (!element) {
      return;
    }

    const compute = () =>
      setIsOverviewClamped(
        !isOverviewExpanded && element.scrollHeight > element.clientHeight
      );

    compute();

    const observer = new ResizeObserver(compute);
    observer.observe(element);

    return () => observer.disconnect();
  }, [game?.overview, isOverviewExpanded]);

  let expandIcon = icons.EXPAND_INDETERMINATE;

  if (expandedState.allExpanded) {
    expandIcon = icons.COLLAPSE;
  } else if (expandedState.allCollapsed) {
    expandIcon = icons.EXPAND;
  }

  if (!game) {
    return null;
  }

  const {
    tvdbId,
    tvMazeId,
    imdbId,
    tmdbId,
    title,
    runtime,
    ratings,
    path,
    pendingPath,
    statistics = {} as Statistics,
    qualityProfileId,
    language,
    status,
    network,
    originalLanguage,
    overview,
    images,
    ports,
    genres,
    tags,
    year,
    lastAired,
  } = game;

  const { contentCount = 0, contentFileCount = 0, sizeOnDisk = 0 } = statistics;

  const statusDetails = getGameStatusDetails(status);
  const runningYears = getRunningYears(status, year, lastAired);

  let contentFilesCountMessage = translate('SeriesDetailsNoEpisodeFiles');

  if (contentFileCount === 1) {
    contentFilesCountMessage = translate('SeriesDetailsOneEpisodeFile');
  } else if (contentFileCount > 1) {
    contentFilesCountMessage = translate('SeriesDetailsCountEpisodeFiles', {
      episodeFileCount: contentFileCount,
    });
  }

  const fanartUrl = getFanartUrl(images);
  const isFetching = isContentsFetching || isContentFilesFetching;
  const isPopulated = isContentsFetched && isContentFilesFetched;

  return (
    <GameDetailsProvider gameId={gameId}>
      <PageContent title={title}>
        <PageToolbar>
          <ToolbarItem
            id="refresh"
            priority={1}
            groupId="left-a"
            label={translate('RefreshAndScan')}
            iconName={icons.REFRESH}
            spinningName={icons.REFRESH}
            title={translate('RefreshAndScanTooltip')}
            isSpinning={isRefreshing}
            onPress={handleRefreshPress}
          />

          <ToolbarItem
            id="search-monitored"
            priority={1}
            groupId="left-a"
            label={translate('SearchMonitored')}
            iconName={icons.SEARCH}
            isDisabled={!monitored || !hasMonitoredContents || !hasContents}
            isSpinning={isSearching}
            title={
              hasMonitoredContents
                ? undefined
                : translate('NoMonitoredEpisodes')
            }
            onPress={handleSearchPress}
          />

          <OverflowDivider groupId="left-a">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="preview-rename"
            priority={1}
            groupId="left-b"
            label={translate('PreviewRename')}
            iconName={icons.ORGANIZE}
            isDisabled={!hasEpisodeFiles}
            onPress={handleOrganizePress}
          />

          <ToolbarItem
            id="manage-episodes"
            priority={1}
            groupId="left-b"
            label={translate('ManageEpisodes')}
            iconName={icons.EPISODE_FILE}
            onPress={handleManageContentsPress}
          />

          <ToolbarItem
            id="history"
            priority={1}
            groupId="left-b"
            label={translate('History')}
            iconName={icons.HISTORY}
            isDisabled={!hasContents}
            onPress={handleGameHistoryPress}
          />

          <OverflowDivider groupId="left-b">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="episode-monitoring"
            priority={1}
            groupId="left-c"
            label={translate('EpisodeMonitoring')}
            iconName={icons.MONITORED}
            onPress={handleMonitorOptionsPress}
          />

          <ToolbarItem
            id="edit"
            priority={1}
            groupId="left-c"
            label={translate('Edit')}
            iconName={icons.EDIT}
            onPress={handleEditGamePress}
          />

          <ToolbarItem
            id="delete"
            priority={1}
            groupId="left-c"
            label={translate('Delete')}
            iconName={icons.DELETE}
            onPress={handleDeleteGamePress}
          />

          <PageToolbarSpacer />

          <ToolbarItem
            id="expand-all"
            priority={2}
            groupId="right"
            label={
              expandedState.allExpanded
                ? translate('CollapseAll')
                : translate('ExpandAll')
            }
            iconName={expandIcon}
            onPress={handleExpandAllPress}
          />
        </PageToolbar>

        <PageContentBody innerClassName={styles.innerContentBody}>
          <div className={styles.header}>
            <div
              className={styles.backdrop}
              style={
                fanartUrl ? { backgroundImage: `url(${fanartUrl})` } : undefined
              }
            >
              <div className={styles.backdropOverlay} />
            </div>

            <div className={styles.headerContent}>
              <GamePoster
                className={styles.poster}
                images={images}
                size={500}
                lazy={false}
                title={title}
              />

              <div className={styles.info}>
                <div className={styles.titleRow}>
                  <div className={styles.titleContainer}>
                    <div className={styles.title}>{title}</div>
                  </div>

                  <div className={styles.gameNavigationButtons}>
                    {previousGame ? (
                      <IconButton
                        className={styles.gameNavigationButton}
                        name={icons.ARROW_LEFT}
                        size={24}
                        title={translate('SeriesDetailsGoTo', {
                          title: previousGame.title,
                        })}
                        aria-label={translate('SeriesDetailsGoTo', {
                          title: previousGame.title,
                        })}
                        to={getSeriesPath(previousGame)}
                      />
                    ) : null}

                    {nextGame ? (
                      <IconButton
                        className={styles.gameNavigationButton}
                        name={icons.ARROW_RIGHT}
                        size={24}
                        title={translate('SeriesDetailsGoTo', {
                          title: nextGame.title,
                        })}
                        aria-label={translate('SeriesDetailsGoTo', {
                          title: nextGame.title,
                        })}
                        to={getSeriesPath(nextGame)}
                      />
                    ) : null}
                  </div>
                </div>

                <div className={styles.details}>
                  {runtime ? (
                    <span className={styles.runtime}>
                      {translate('SeriesDetailsRuntime', { runtime })}
                    </span>
                  ) : null}

                  {ratings.value ? (
                    <HeartRating rating={ratings.value} votes={ratings.votes} />
                  ) : null}

                  {genres.length ? (
                    <GameGenres className={styles.genres} genres={genres} />
                  ) : null}

                  {runningYears ? <span>{runningYears}</span> : null}
                </div>

                <div className={styles.detailsChips}>
                  <div className={styles.chipsRow}>
                    <Link
                      className={styles.monitoredToggle}
                      isDisabled={isTogglingGameMonitored}
                      aria-pressed={monitored}
                      onPress={handleMonitorToggle}
                    >
                      <Label
                        className={styles.detailsLabel}
                        size={sizes.LARGE}
                        icon={icons.MONITORED}
                        iconFilled={monitored}
                        interactive={true}
                      >
                        <span className={styles.monitoredText}>
                          {monitored
                            ? translate('Monitored')
                            : translate('Unmonitored')}
                        </span>
                      </Label>
                    </Link>

                    <Tooltip
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.EXTERNAL_LINK}
                          interactive={true}
                        >
                          <span className={styles.links}>
                            {translate('Links')}
                          </span>
                        </Label>
                      }
                      contentRole="dialog"
                      tooltip={
                        <GameDetailsLinks
                          tvdbId={tvdbId}
                          tvMazeId={tvMazeId}
                          imdbId={imdbId}
                          tmdbId={tmdbId}
                        />
                      }
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    {tags.length ? (
                      <Tooltip
                        anchor={
                          <Label
                            className={styles.detailsLabel}
                            size={sizes.LARGE}
                            icon={icons.TAGS}
                            interactive={true}
                          >
                            <span className={styles.tags}>
                              {translate('Tags')}
                            </span>
                          </Label>
                        }
                        tooltip={<GameTags gameId={gameId} />}
                        kind={kinds.DEFAULT}
                        position={tooltipPositions.BOTTOM}
                      />
                    ) : null}
                  </div>

                  <div className={styles.chipsRow}>
                    <GameProgressLabel
                      className={styles.gameProgressLabel}
                      gameId={gameId}
                      monitored={monitored}
                      contentCount={contentCount}
                      contentFileCount={contentFileCount}
                    />

                    <Tooltip
                      accessibleLabel={translate('SizeOnDisk')}
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.DRIVE}
                        >
                          <span className={styles.sizeOnDisk}>
                            {formatBytes(sizeOnDisk)}
                          </span>
                        </Label>
                      }
                      tooltip={<span>{contentFilesCountMessage}</span>}
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    <Label
                      className={styles.detailsLabel}
                      title={translate('QualityProfile')}
                      size={sizes.LARGE}
                      icon={icons.PROFILE}
                    >
                      <span className={styles.qualityProfileName}>
                        <QualityProfileName
                          qualityProfileId={qualityProfileId}
                        />
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={translate('Language')}
                      size={sizes.LARGE}
                      icon={icons.LANGUAGE}
                    >
                      <span className={styles.languageName}>
                        {language.name}
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={statusDetails.message}
                      size={sizes.LARGE}
                      kind={status === 'deleted' ? kinds.INVERSE : undefined}
                      icon={statusDetails.icon}
                    >
                      <span className={styles.statusName}>
                        {statusDetails.title}
                      </span>
                    </Label>

                    {originalLanguage?.name ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalLanguage')}
                        size={sizes.LARGE}
                        icon={icons.LANGUAGE}
                      >
                        <span className={styles.originalLanguageName}>
                          {originalLanguage.name}
                        </span>
                      </Label>
                    ) : null}

                    {originalCountryName ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalCountry')}
                        size={sizes.LARGE}
                        icon={icons.GLOBE}
                      >
                        <span className={styles.originalCountry}>
                          {originalCountryName}
                        </span>
                      </Label>
                    ) : null}

                    {network ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('Network')}
                        size={sizes.LARGE}
                        icon={icons.NETWORK}
                      >
                        <span className={styles.network}>{network}</span>
                      </Label>
                    ) : null}
                  </div>
                </div>

                <div className={styles.heroFooter}>
                  <GameDetailsPath path={path} pendingPath={pendingPath} />

                  <MetadataAttribution />
                </div>
              </div>
            </div>
          </div>

          <div className={styles.contentContainer}>
            {overview ? (
              <section className={styles.overviewSection}>
                <div className={styles.overviewFrame} aria-hidden="true">
                  <span className={styles.overviewLabel}>
                    {translate('Overview')}
                  </span>
                </div>

                <p
                  ref={overviewRef}
                  className={classNames(
                    styles.overview,
                    !isOverviewExpanded && styles.overviewClamped
                  )}
                >
                  {overview}
                </p>

                {isOverviewClamped || isOverviewExpanded ? (
                  <Link
                    className={styles.overviewToggle}
                    onPress={handleToggleOverview}
                  >
                    {isOverviewExpanded ? translate('Less') : translate('More')}
                  </Link>
                ) : null}
              </section>
            ) : null}

            {!isPopulated && !contentsError && !contentFilesError ? (
              <LoadingIndicator />
            ) : null}

            {!isFetching && contentsError ? (
              <Alert kind={kinds.DANGER}>
                {translate('EpisodesLoadError')}
              </Alert>
            ) : null}

            {!isFetching && contentFilesError ? (
              <Alert kind={kinds.DANGER}>
                {translate('ContentFilesLoadError')}
              </Alert>
            ) : null}

            {isPopulated && !!ports.length ? (
              <div>
                {ports
                  .slice(0)
                  .reverse()
                  .map((port) => {
                    return (
                      <GameDetailsPort
                        key={port.platformId}
                        gameId={gameId}
                        {...port}
                        isExpanded={expandedState.ports[port.platformId]}
                        onExpandPress={handleExpandPress}
                      />
                    );
                  })}
              </div>
            ) : null}

            {isPopulated && !ports.length ? (
              <Alert kind={kinds.WARNING}>
                {translate('NoEpisodeInformation')}
              </Alert>
            ) : null}
          </div>

          <OrganizePreviewModal
            isOpen={isOrganizeModalOpen}
            seriesId={gameId}
            onModalClose={handleOrganizeModalClose}
          />

          <InteractiveImportModal
            isOpen={isManageContentsOpen}
            seriesId={gameId}
            title={title}
            folder={path}
            optionsStore={manageEpisodesOptionsStore}
            showSeries={false}
            allowSeriesChange={false}
            showDelete={true}
            showImportMode={false}
            modalTitle={translate('ManageEpisodes')}
            onModalClose={handleManageContentsModalClose}
          />

          <GameHistoryModal
            isOpen={isGameHistoryModalOpen}
            gameId={gameId}
            onModalClose={handleGameHistoryModalClose}
          />

          <EditGameModal
            isOpen={isEditGameModalOpen}
            gameId={gameId}
            onModalClose={handleEditGameModalClose}
            onDeleteGamePress={handleDeleteGamePress}
          />

          <DeleteGameModal
            isOpen={isDeleteGameModalOpen}
            gameId={gameId}
            onModalClose={handleDeleteGameModalClose}
          />

          <MonitoringOptionsModal
            isOpen={isMonitorOptionsModalOpen}
            gameId={gameId}
            onModalClose={handleMonitorOptionsClose}
          />
        </PageContentBody>
      </PageContent>
    </GameDetailsProvider>
  );
}

export default GameDetails;
