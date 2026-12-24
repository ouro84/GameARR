import classNames from 'classnames';
import React, { useCallback, useMemo, useRef, useState } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { useAppDimension } from 'App/appStore';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageJumpBar, { PageJumpBarItems } from 'Components/Page/PageJumpBar';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import { PageToolbarButtonProps } from 'Components/Page/Toolbar/PageToolbarButton';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import TableOptionsModal from 'Components/Table/TableOptions/TableOptionsModal';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import Game from 'Game/Game';
import {
  setGameOption,
  setGameSort,
  setGameTableOptions,
  useGameOptions,
} from 'Game/gameOptionsStore';
import NoGames from 'Game/NoGames';
import { FILTERS, useGameIndex } from 'Game/useGames';
import { icons, kinds } from 'Helpers/Props';
import { DESCENDING } from 'Helpers/Props/sortDirections';
import { TableOptionsChangePayload } from 'typings/Table';
import translate from 'Utilities/String/translate';
import GameIndexFooter from './GameIndexFooter';
import GameIndexFilterMenu from './Menus/GameIndexFilterMenu';
import GameIndexSortMenu from './Menus/GameIndexSortMenu';
import GameIndexViewMenu from './Menus/GameIndexViewMenu';
import GameIndexOverviews from './Overview/GameIndexOverviews';
import GameIndexOverviewOptionsModal from './Overview/Options/GameIndexOverviewOptionsModal';
import GameIndexPosters from './Posters/GameIndexPosters';
import GameIndexPosterOptionsModal from './Posters/Options/GameIndexPosterOptionsModal';
import GameIndexSelectAllButton from './Select/GameIndexSelectAllButton';
import GameIndexSelectAllMenuItem from './Select/GameIndexSelectAllMenuItem';
import GameIndexSelectFooter from './Select/GameIndexSelectFooter';
import GameIndexSelectModeButton from './Select/GameIndexSelectModeButton';
import GameIndexSelectModeMenuItem from './Select/GameIndexSelectModeMenuItem';
import GameIndexTable from './Table/GameIndexTable';
import GameIndexTableOptions from './Table/GameIndexTableOptions';
import styles from './GameIndex.module.css';

function getViewComponent(view: string) {
  if (view === 'posters') return GameIndexPosters;
  if (view === 'overview') return GameIndexOverviews;

  return GameIndexTable;
}

function getOptionsIcon(view: string) {
  if (view === 'posters') return icons.POSTER;
  if (view === 'overview') return icons.OVERVIEW;

  return icons.TABLE;
}

function GameIndex() {
  const gameIndex = useGameIndex();

  return (
    <QueueDetailsProvider all={true}>
      <SelectProvider items={gameIndex.data}>
        <GameIndexBody gameIndex={gameIndex} />
      </SelectProvider>
    </QueueDetailsProvider>
  );
}

interface GameIndexBodyProps {
  gameIndex: ReturnType<typeof useGameIndex>;
}

function GameIndexBody({ gameIndex }: GameIndexBodyProps) {
  const {
    isLoading: isFetching,
    isFetched,
    isError: error,
    data,
    totalItems,
  } = gameIndex;

  const { selectedFilterKey, sortKey, sortDirection, view, columns } =
    useGameOptions();
  const filters = FILTERS;

  const customFilters = useCustomFiltersList('series');

  const executeCommand = useExecuteCommand();
  const isRssSyncExecuting = useCommandExecuting(CommandNames.RssSync);
  const isRefreshingGame = useCommandExecuting(CommandNames.RefreshSeries);
  const isSmallScreen = useAppDimension('isSmallScreen');
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [isOptionsModalOpen, setIsOptionsModalOpen] = useState(false);
  const [jumpToCharacter, setJumpToCharacter] = useState<string | undefined>(
    undefined
  );
  const [isSelectMode, setIsSelectMode] = useState(false);
  const { anySelected, getSelectedIds } = useSelect<Game>();

  let refreshLabel = translate('UpdateAll');

  if (anySelected) {
    refreshLabel = translate('UpdateSelected');
  } else if (selectedFilterKey !== 'all') {
    refreshLabel = translate('UpdateFiltered');
  }

  const handleRefreshGamePress = useCallback(() => {
    const gamesToRefresh =
      isSelectMode && anySelected ? getSelectedIds() : data.map((m) => m.id);

    executeCommand({
      name: CommandNames.RefreshSeries,
      gameIds: gamesToRefresh,
    });
  }, [executeCommand, anySelected, isSelectMode, data, getSelectedIds]);

  const onRssSyncPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RssSync,
    });
  }, [executeCommand]);

  const onSelectModePress = useCallback(() => {
    setIsSelectMode((val) => !val);
  }, []);

  const onTableOptionChange = useCallback(
    (
      payload: TableOptionsChangePayload & {
        tableOptions?: { showBanners?: boolean; showSearchAction?: boolean };
      }
    ) => {
      if (payload.tableOptions) {
        setGameTableOptions(payload.tableOptions);
      } else if (payload.columns) {
        setGameOption('columns', payload.columns);
      }
    },
    []
  );

  const onViewSelect = useCallback(
    (value: string) => {
      setGameOption('view', value);

      if (scrollerRef.current) {
        scrollerRef.current.scrollTo(0, 0);
      }
    },
    [scrollerRef]
  );

  const onSortSelect = useCallback((value: string) => {
    setGameSort({ sortKey: value });
  }, []);

  const onFilterSelect = useCallback((value: string | number) => {
    setGameOption('selectedFilterKey', value);
  }, []);

  const onOptionsPress = useCallback(
    () => setIsOptionsModalOpen(true),
    [setIsOptionsModalOpen]
  );

  const onOptionsModalClose = useCallback(
    () => setIsOptionsModalOpen(false),
    [setIsOptionsModalOpen]
  );

  const onJumpBarItemPress = useCallback(
    (character: string) => {
      setJumpToCharacter(character);
    },
    [setJumpToCharacter]
  );

  const onScroll = useCallback(() => {
    setJumpToCharacter(undefined);
  }, [setJumpToCharacter]);

  const [tableOptionsModalOpen, setTableOptionsModalOpen] = useState(false);

  const handleTableOptionsPress = useCallback(
    () => setTableOptionsModalOpen(true),
    []
  );

  const handleTableOptionsModalClose = useCallback(
    () => setTableOptionsModalOpen(false),
    []
  );

  const handleOptionsTrigger = useCallback(() => {
    if (view === 'table') {
      handleTableOptionsPress();
    } else {
      onOptionsPress();
    }
  }, [view, handleTableOptionsPress, onOptionsPress]);

  const isLoaded = !!(!error && isFetched && data.length);
  const hasNoGames = !totalItems;

  const renderSelectButton = useCallback(
    ({ label, iconName }: PageToolbarButtonProps) => (
      <GameIndexSelectModeButton
        label={label}
        iconName={iconName}
        isSelectMode={isSelectMode}
        onPress={onSelectModePress}
      />
    ),
    [isSelectMode, onSelectModePress]
  );

  const renderSelectOverflow = useCallback(
    ({ label, iconName }: PageToolbarButtonProps) => (
      <GameIndexSelectModeMenuItem
        label={label}
        iconName={iconName}
        isSelectMode={isSelectMode}
        onPress={onSelectModePress}
      />
    ),
    [isSelectMode, onSelectModePress]
  );

  const renderSelectAllButton = useCallback(
    () => <GameIndexSelectAllButton />,
    []
  );

  const renderSelectAllOverflow = useCallback(
    ({ label }: PageToolbarButtonProps) => (
      <GameIndexSelectAllMenuItem label={label} isSelectMode={isSelectMode} />
    ),
    [isSelectMode]
  );

  const jumpBarItems: PageJumpBarItems = useMemo(() => {
    // Reset if not sorting by sortTitle
    if (sortKey !== 'sortTitle') {
      return {
        characters: {},
        order: [],
      };
    }

    const characters = data.reduce((acc: Record<string, number>, item) => {
      let char = item.sortTitle.charAt(0);

      if (!isNaN(Number(char))) {
        char = '#';
      }

      if (char in acc) {
        acc[char] = acc[char] + 1;
      } else {
        acc[char] = 1;
      }

      return acc;
    }, {});

    const order = Object.keys(characters).sort();

    // Reverse if sorting descending
    if (sortDirection === DESCENDING) {
      order.reverse();
    }

    return {
      characters,
      order,
    };
  }, [data, sortKey, sortDirection]);
  const showJumpBar = isLoaded && !!jumpBarItems.order.length;

  const ViewComponent = useMemo(() => getViewComponent(view), [view]);

  return (
    <PageContent title={translate('Series')}>
      <PageToolbar>
        <ToolbarItem
          id="refresh"
          priority={1}
          groupId="left-a"
          label={refreshLabel}
          iconName={icons.REFRESH}
          isSpinning={isRefreshingGame}
          isDisabled={hasNoGames}
          onPress={handleRefreshGamePress}
        />

        <ToolbarItem
          id="rss"
          priority={1}
          groupId="left-a"
          label={translate('RssSync')}
          iconName={icons.RSS}
          isSpinning={isRssSyncExecuting}
          isDisabled={hasNoGames}
          onPress={onRssSyncPress}
        />

        <OverflowDivider groupId="left-a">
          <PageToolbarSeparator />
        </OverflowDivider>

        <ToolbarItem
          id="select"
          priority={1}
          groupId="left-b"
          label={
            isSelectMode
              ? translate('StopSelecting')
              : translate('SelectMultipleSeries')
          }
          iconName={isSelectMode ? icons.SERIES_ENDED : icons.CHECK}
          renderButton={renderSelectButton}
          renderOverflow={renderSelectOverflow}
          onPress={onSelectModePress}
        />

        {isSelectMode ? (
          <ToolbarItem
            id="selectall"
            priority={1}
            groupId="left-b"
            label={translate('SelectAll')}
            iconName={icons.CHECK_SQUARE}
            renderButton={renderSelectAllButton}
            renderOverflow={renderSelectAllOverflow}
          />
        ) : null}

        <OverflowDivider groupId="left-b">
          <PageToolbarSeparator />
        </OverflowDivider>

        <PageToolbarSpacer />

        <ToolbarItem
          id="options"
          priority={2}
          groupId="right"
          label={translate('Options')}
          iconName={getOptionsIcon(view)}
          isDisabled={hasNoGames}
          onPress={handleOptionsTrigger}
        />

        <OverflowDivider groupId="right">
          <PageToolbarSeparator />
        </OverflowDivider>

        <ToolbarItem id="view" pinned={true}>
          <GameIndexViewMenu
            view={view}
            isDisabled={hasNoGames}
            onViewSelect={onViewSelect}
          />
        </ToolbarItem>

        <ToolbarItem id="sort" pinned={true}>
          <GameIndexSortMenu
            sortKey={sortKey}
            sortDirection={sortDirection}
            isDisabled={hasNoGames}
            onSortSelect={onSortSelect}
          />
        </ToolbarItem>

        <ToolbarItem id="filter" pinned={true}>
          <GameIndexFilterMenu
            selectedFilterKey={selectedFilterKey}
            filters={filters}
            customFilters={customFilters}
            isDisabled={hasNoGames}
            onFilterSelect={onFilterSelect}
          />
        </ToolbarItem>
      </PageToolbar>
      <div className={styles.pageContentBodyWrapper}>
        <PageContentBody
          ref={scrollerRef}
          className={styles.contentBody}
          innerClassName={classNames(
            (styles as unknown as Record<string, string>)[
              `${view}InnerContentBody`
            ],
            showJumpBar && styles.hasJumpBar
          )}
          scrollPositionKey="seriesIndex"
          onScroll={onScroll}
        >
          {isFetching && !isFetched ? <LoadingIndicator /> : null}

          {!isFetching && !!error ? (
            <Alert kind={kinds.DANGER}>{translate('SeriesLoadError')}</Alert>
          ) : null}

          {isLoaded ? (
            <div className={styles.contentBodyContainer}>
              <ViewComponent
                scrollerRef={scrollerRef}
                items={data}
                sortKey={sortKey}
                sortDirection={sortDirection}
                jumpToCharacter={jumpToCharacter}
                isSelectMode={isSelectMode}
                isSmallScreen={isSmallScreen}
              />

              <GameIndexFooter />
            </div>
          ) : null}

          {!error && isFetched && !data.length ? (
            <NoGames totalItems={totalItems} />
          ) : null}
        </PageContentBody>
        {showJumpBar ? (
          <PageJumpBar items={jumpBarItems} onItemPress={onJumpBarItemPress} />
        ) : null}
      </div>

      {isSelectMode ? <GameIndexSelectFooter /> : null}

      {view === 'posters' ? (
        <GameIndexPosterOptionsModal
          isOpen={isOptionsModalOpen}
          onModalClose={onOptionsModalClose}
        />
      ) : null}
      {view === 'overview' ? (
        <GameIndexOverviewOptionsModal
          isOpen={isOptionsModalOpen}
          onModalClose={onOptionsModalClose}
        />
      ) : null}

      <TableOptionsModal
        isOpen={tableOptionsModalOpen}
        columns={columns}
        optionsComponent={GameIndexTableOptions}
        onTableOptionChange={onTableOptionChange}
        onModalClose={handleTableOptionsModalClose}
      />
    </PageContent>
  );
}

export default GameIndex;
