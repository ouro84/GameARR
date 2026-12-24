import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useAppDimension } from 'App/appStore';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import SpinnerIcon from 'Components/SpinnerIcon';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Popover from 'Components/Tooltip/Popover';
import Episode from 'Episode/Episode';
import {
  setEpisodeOptions,
  setEpisodeSort,
  useEpisodeOptions,
} from 'Episode/episodeOptionsStore';
import { getQueryKey, useToggleEpisodesMonitored } from 'Episode/useEpisode';
import { useSeasonEpisodes } from 'Episode/useEpisodes';
import { Statistics } from 'Game/Game';
import GameHistoryModal from 'Game/History/GameHistoryModal';
import PortInteractiveSearchModal from 'Game/Search/PortInteractiveSearchModal';
import { useGame, useTogglePortMonitored } from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { align, icons, tooltipPositions } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageEpisodesOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import { TableOptionsChangePayload } from 'typings/Table';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import isAfter from 'Utilities/Date/isAfter';
import isBefore from 'Utilities/Date/isBefore';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import ContentRow from './ContentRow';
import PortInfo from './PortInfo';
import PortProgressLabel from './PortProgressLabel';
import styles from './GameDetailsPort.module.css';

function getPortStatistics(contents: Episode[]) {
  let contentCount = 0;
  let contentFileCount = 0;
  let totalContentCount = 0;
  let monitoredContentCount = 0;
  let hasMonitoredContents = false;
  const sizeOnDisk = 0;

  contents.forEach((content) => {
    if (
      content.contentFileId ||
      (content.monitored && isBefore(content.releaseDate))
    ) {
      contentCount++;
    }

    if (content.contentFileId) {
      contentFileCount++;
    }

    if (content.monitored) {
      monitoredContentCount++;
      hasMonitoredContents = true;
    }

    totalContentCount++;
  });

  return {
    contentCount,
    contentFileCount,
    totalContentCount,
    monitoredContentCount,
    hasMonitoredContents,
    sizeOnDisk,
  };
}

function useIsSearching(gameId: number, platformId: number) {
  const { data: commands } = useCommands();
  return isCommandExecuting(
    findCommand(commands, {
      name: CommandNames.PortSearch,
      gameId,
      platformId,
    })
  );
}

interface GameDetailsPortProps {
  gameId: number;
  monitored: boolean;
  platformId: number;
  statistics?: Statistics;
  title?: string;
  isExpanded?: boolean;
  onExpandPress: (platformId: number, isExpanded: boolean) => void;
}

function GameDetailsPort({
  gameId,
  monitored,
  platformId,
  statistics = {} as Statistics,
  title,
  isExpanded,
  onExpandPress,
}: GameDetailsPortProps) {
  const executeCommand = useExecuteCommand();
  const { monitored: gameMonitored, path } = useGame(gameId)!;
  const { data: items } = useSeasonEpisodes(gameId, platformId);

  const { columns, sortKey, sortDirection } = useEpisodeOptions();

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isSearching = useIsSearching(gameId, platformId);

  const { sizeOnDisk = 0 } = statistics;

  const {
    contentCount,
    contentFileCount,
    totalContentCount,
    monitoredContentCount,
    hasMonitoredContents,
  } = getPortStatistics(items);

  const previousContentFileCount = usePrevious(contentFileCount);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isManageContentsOpen, setIsManageContentsOpen] = useState(false);
  const [isHistoryModalOpen, setIsHistoryModalOpen] = useState(false);
  const [isInteractiveSearchModalOpen, setIsInteractiveSearchModalOpen] =
    useState(false);

  const { toggleEpisodesMonitored, isToggling, togglingEpisodeIds } =
    useToggleEpisodesMonitored(getQueryKey('episodes')!);

  const { togglePortMonitored, isTogglingPortMonitored } =
    useTogglePortMonitored(gameId);

  const lastToggledContent = useRef<number | null>(null);
  const hasSetInitalExpand = useRef(false);

  const portTitle = translate('SeasonNumberToken', {
    seasonNumber: platformId,
  });
  const portActionsLabel = translate('SeasonActions', {
    season: portTitle,
  });
  const showContentsLabel = translate('ShowEpisodesForSeason', {
    season: portTitle,
  });
  const hideContentsLabel = translate('HideEpisodesForSeason', {
    season: portTitle,
  });
  const monitorPortLabel = translate(
    monitored ? 'StopMonitoringSeason' : 'MonitorSeason',
    { season: portTitle }
  );
  const searchPortLabel = translate('SearchForMonitoredEpisodesInSeason', {
    season: portTitle,
  });
  const noMonitoredContentsLabel = translate('NoMonitoredEpisodesInSeason', {
    season: portTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForSeason', {
    season: portTitle,
  });
  const previewRenameLabel = translate('PreviewRenameForSeason', {
    season: portTitle,
  });
  const manageContentsLabel = translate('ManageContentFilesForPort', {
    port: portTitle,
  });
  const historyLabel = translate('ViewHistoryForSeason', {
    season: portTitle,
  });

  const handleMonitorPortPress = useCallback(
    (value: boolean) => {
      togglePortMonitored({
        platformId,
        monitored: value,
      });
    },
    [platformId, togglePortMonitored]
  );

  const handleExpandPress = useCallback(() => {
    onExpandPress(platformId, !isExpanded);
  }, [platformId, isExpanded, onExpandPress]);

  const handleMonitorContentPress = useCallback(
    (
      contentId: number,
      value: boolean,
      { shiftKey }: { shiftKey: boolean }
    ) => {
      const lastToggled = lastToggledContent.current;
      const contentIds = new Set([contentId]);

      if (shiftKey && lastToggled) {
        const { lower, upper } = getToggledRange(items, contentId, lastToggled);

        for (let i = lower; i < upper; i++) {
          contentIds.add(items[i].id);
        }
      }

      lastToggledContent.current = contentId;

      toggleEpisodesMonitored({
        contentIds: Array.from(contentIds),
        monitored: value,
      });
    },
    [items, toggleEpisodesMonitored]
  );

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.PortSearch,
      gameId,
      platformId,
    });
  }, [gameId, platformId, executeCommand]);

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

  const handleHistoryPress = useCallback(() => {
    setIsHistoryModalOpen(true);
  }, []);

  const handleHistoryModalClose = useCallback(() => {
    setIsHistoryModalOpen(false);
  }, []);

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchModalOpen(true);
  }, []);

  const handleInteractiveSearchModalClose = useCallback(() => {
    setIsInteractiveSearchModalOpen(false);
  }, []);

  const handleSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setEpisodeSort({
        sortKey,
        sortDirection,
      });
    },
    []
  );

  const handleTableOptionChange = useCallback(
    (payload: TableOptionsChangePayload) => {
      setEpisodeOptions(payload);
    },
    []
  );

  useEffect(() => {
    if (hasSetInitalExpand.current || items.length === 0) {
      return;
    }

    hasSetInitalExpand.current = true;

    const expand =
      items.some(
        (item) =>
          isAfter(item.releaseDate) || isAfter(item.releaseDate, { days: -30 })
      ) || items.every((item) => !item.releaseDate);

    onExpandPress(platformId, expand);
  }, [items, gameId, platformId, onExpandPress]);

  useEffect(() => {
    if ((previousContentFileCount ?? 0) > 0 && contentFileCount === 0) {
      setIsOrganizeModalOpen(false);
      setIsManageContentsOpen(false);
    }
  }, [contentFileCount, previousContentFileCount]);

  return (
    <div className={styles.port}>
      <div className={styles.header}>
        <div className={styles.left}>
          <MonitorToggleButton
            monitored={monitored}
            isDisabled={!gameMonitored && !monitored}
            isSaving={isTogglingPortMonitored}
            size={24}
            title={monitorPortLabel}
            onPress={handleMonitorPortPress}
          />

          <div className={styles.portInfo}>
            <div className={styles.portLabel}>{portTitle}</div>
            {title ? (
              <div className={styles.portTitle} title={title}>
                {title}
              </div>
            ) : null}
          </div>

          <div className={styles.portStats}>
            <Popover
              className={styles.contentCountTooltip}
              canFlip={true}
              anchor={
                <PortProgressLabel
                  className={styles.portStatsLabel}
                  gameId={gameId}
                  platformId={platformId}
                  monitored={monitored}
                  contentCount={contentCount}
                  contentFileCount={contentFileCount}
                />
              }
              title={translate('SeasonInformation')}
              body={
                <div>
                  <PortInfo
                    totalContentCount={totalContentCount}
                    monitoredContentCount={monitoredContentCount}
                    contentFileCount={contentFileCount}
                    sizeOnDisk={sizeOnDisk}
                  />
                </div>
              }
              position={tooltipPositions.BOTTOM}
            />

            {sizeOnDisk ? (
              <Label
                className={styles.portStatsLabel}
                kind="default"
                size="large"
              >
                {formatBytes(sizeOnDisk)}
              </Label>
            ) : null}
          </div>
        </div>

        <Link
          className={styles.expandButton}
          aria-label={isExpanded ? hideContentsLabel : showContentsLabel}
          onPress={handleExpandPress}
        >
          <Icon
            className={styles.expandButtonIcon}
            name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
            title={isExpanded ? hideContentsLabel : showContentsLabel}
            size={24}
          />
          {isSmallScreen ? null : <span>&nbsp;</span>}
        </Link>

        {isSmallScreen ? (
          <Menu
            className={styles.actionsMenu}
            alignMenu={align.RIGHT}
            enforceMaxHeight={false}
          >
            <MenuButton
              className={styles.actionsMenuButton}
              aria-label={portActionsLabel}
            >
              <Icon name={icons.ACTIONS} size={22} />
            </MenuButton>

            <MenuContent className={styles.actionsMenuContent}>
              <MenuItem
                isDisabled={
                  isSearching || !hasMonitoredContents || !gameMonitored
                }
                aria-label={
                  hasMonitoredContents && gameMonitored
                    ? searchPortLabel
                    : noMonitoredContentsLabel
                }
                onPress={handleSearchPress}
              >
                <SpinnerIcon
                  className={styles.actionMenuIcon}
                  name={icons.SEARCH}
                  isSpinning={isSearching}
                />

                {translate('Search')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalContentCount}
                aria-label={interactiveSearchLabel}
                onPress={handleInteractiveSearchPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.INTERACTIVE}
                />

                {translate('InteractiveSearch')}
              </MenuItem>

              <MenuItem
                isDisabled={!contentFileCount}
                aria-label={previewRenameLabel}
                onPress={handleOrganizePress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.ORGANIZE} />

                {translate('PreviewRename')}
              </MenuItem>

              <MenuItem
                isDisabled={!contentFileCount}
                aria-label={manageContentsLabel}
                onPress={handleManageContentsPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.EPISODE_FILE}
                />

                {translate('ManageEpisodes')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalContentCount}
                aria-label={historyLabel}
                onPress={handleHistoryPress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.HISTORY} />

                {translate('History')}
              </MenuItem>
            </MenuContent>
          </Menu>
        ) : (
          <div className={styles.actions}>
            <SpinnerIconButton
              className={styles.actionButton}
              name={icons.SEARCH}
              title={
                hasMonitoredContents && gameMonitored
                  ? searchPortLabel
                  : noMonitoredContentsLabel
              }
              aria-label={
                hasMonitoredContents && gameMonitored
                  ? searchPortLabel
                  : noMonitoredContentsLabel
              }
              size={20}
              isSpinning={isSearching}
              isDisabled={
                isSearching || !hasMonitoredContents || !gameMonitored
              }
              onPress={handleSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.INTERACTIVE}
              title={interactiveSearchLabel}
              aria-label={interactiveSearchLabel}
              size={20}
              isDisabled={!totalContentCount}
              onPress={handleInteractiveSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.ORGANIZE}
              title={previewRenameLabel}
              aria-label={previewRenameLabel}
              size={20}
              isDisabled={!contentFileCount}
              onPress={handleOrganizePress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.EPISODE_FILE}
              title={manageContentsLabel}
              aria-label={manageContentsLabel}
              size={20}
              isDisabled={!contentFileCount}
              onPress={handleManageContentsPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.HISTORY}
              title={historyLabel}
              aria-label={historyLabel}
              size={20}
              isDisabled={!totalContentCount}
              onPress={handleHistoryPress}
            />
          </div>
        )}
      </div>

      <div>
        {isExpanded ? (
          <div className={styles.contents}>
            {items.length ? (
              <Table
                columns={columns}
                sortKey={sortKey}
                sortDirection={sortDirection}
                onSortPress={handleSortPress}
                onTableOptionChange={handleTableOptionChange}
              >
                <TableBody>
                  {items.map((item) => {
                    return (
                      <ContentRow
                        key={item.id}
                        columns={columns}
                        {...item}
                        isSaving={
                          isToggling && togglingEpisodeIds.includes(item.id)
                        }
                        onMonitorContentPress={handleMonitorContentPress}
                      />
                    );
                  })}
                </TableBody>
              </Table>
            ) : (
              <div className={styles.noContents}>
                {translate('NoEpisodesInThisSeason')}
              </div>
            )}

            <div className={styles.collapseButtonContainer}>
              <IconButton
                iconClassName={styles.collapseButtonIcon}
                name={icons.COLLAPSE}
                size={20}
                title={hideContentsLabel}
                aria-label={hideContentsLabel}
                onPress={handleExpandPress}
              />
            </div>
          </div>
        ) : null}
      </div>

      <OrganizePreviewModal
        isOpen={isOrganizeModalOpen}
        seriesId={gameId}
        seasonNumber={platformId}
        onModalClose={handleOrganizeModalClose}
      />

      <InteractiveImportModal
        isOpen={isManageContentsOpen}
        seriesId={gameId}
        seasonNumber={platformId}
        title={portTitle}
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
        isOpen={isHistoryModalOpen}
        gameId={gameId}
        platformId={platformId}
        onModalClose={handleHistoryModalClose}
      />

      <PortInteractiveSearchModal
        isOpen={isInteractiveSearchModalOpen}
        contentCount={totalContentCount}
        gameId={gameId}
        platformId={platformId}
        onModalClose={handleInteractiveSearchModalClose}
      />
    </div>
  );
}

export default GameDetailsPort;
