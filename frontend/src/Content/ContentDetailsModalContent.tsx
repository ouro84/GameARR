import { useQueryClient } from '@tanstack/react-query';
import React, { useCallback, useMemo, useRef, useState } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-tabs';
import { EpisodeQueueDetailsProvider } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalHeader from 'Components/Modal/ModalHeader';
import SpinnerIcon from 'Components/SpinnerIcon';
import Content from 'Content/Content';
import ContentDetailsTab from 'Content/ContentDetailsTab';
import contentEntities from 'Content/contentEntities';
import ContentStatusLabel from 'Content/ContentStatusLabel';
import useContent, {
  ContentEntity,
  getQueryKey,
  useToggleContentsMonitored,
} from 'Content/useContent';
import Game from 'Game/Game';
import { useGame } from 'Game/useGames';
import { icons, kinds, sizes } from 'Helpers/Props';
import InteractiveSearchFilters from 'InteractiveSearch/InteractiveSearchFilters';
import {
  hasFetchedReleases,
  useClearReleasesOnUnmount,
} from 'InteractiveSearch/useReleases';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import ContentHistory from './History/ContentHistory';
import PortContentNumber from './PortContentNumber';
import ContentSearch from './Search/ContentSearch';
import ContentSummary from './Summary/ContentSummary';
import styles from './ContentDetailsModalContent.module.css';

const TABS: ContentDetailsTab[] = ['details', 'history', 'search'];

export interface ContentDetailsModalContentProps {
  contentId: number;
  contentEntity: ContentEntity;
  gameId: number;
  contentTitle: string;
  selectedTab?: ContentDetailsTab;
  startInteractiveSearch?: boolean;
  onTabChange(isSearch: boolean): void;
  onModalClose(): void;
}

function ContentDetailsModalContent({
  contentId,
  contentEntity = contentEntities.CONTENTS,
  gameId,
  contentTitle,
  startInteractiveSearch = false,
  selectedTab = 'details',
  onTabChange,
  onModalClose,
}: ContentDetailsModalContentProps) {
  const [currentlySelectedTab, setCurrentlySelectedTab] = useState(selectedTab);
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const queryClient = useQueryClient();

  const [isInteractiveSearchOpen, setIsInteractiveSearchOpen] = useState(
    () =>
      startInteractiveSearch || hasFetchedReleases(queryClient, { contentId })
  );

  const {
    title: gameTitle,
    titleSlug,
    monitored: gameMonitored,
    runtime,
  } = useGame(gameId) as Game;

  const content = useContent(contentId, contentEntity) as Content;

  const { contentFileId, platformId, contentNumber, monitored } = content;

  const { toggleContentsMonitored, isToggling } = useToggleContentsMonitored(
    getQueryKey(contentEntity)!
  );

  useClearReleasesOnUnmount({ contentId });

  const handleTabSelect = useCallback(
    (selectedIndex: number) => {
      const tab = TABS[selectedIndex];
      onTabChange(tab === 'search');
      setCurrentlySelectedTab(tab);
    },
    [onTabChange]
  );

  const handleMonitorContentPress = useCallback(() => {
    toggleContentsMonitored({
      contentIds: [contentId],
      monitored: !monitored,
    });
  }, [contentId, monitored, toggleContentsMonitored]);

  const canToggleMonitored = gameMonitored || monitored;

  let monitorTitle = translate('ToggleMonitoredSeriesUnmonitored');

  if (canToggleMonitored) {
    monitorTitle = monitored
      ? translate('ToggleMonitoredToUnmonitored')
      : translate('ToggleUnmonitoredToMonitored');
  }

  const queueContentIds = useMemo(() => [contentId], [contentId]);

  const searchPayload = useMemo(() => ({ contentId }), [contentId]);

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchOpen(true);
  }, []);

  const gameLink = getSeriesPath({ id: gameId, titleSlug });

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader className={styles.header}>
        <div className={styles.scope}>
          <Link
            className={styles.scopeGame}
            to={gameLink}
            onPress={onModalClose}
          >
            {gameTitle}
          </Link>

          <span className={styles.scopeSeparator}>/</span>

          <span className={styles.scopeContent}>
            <PortContentNumber
              platformId={platformId}
              contentNumber={contentNumber}
            />
          </span>
        </div>

        <div className={styles.contentTitle}>{contentTitle}</div>

        <div className={styles.labels}>
          <Link
            className={styles.monitoredToggle}
            title={monitorTitle}
            aria-label={monitorTitle}
            isDisabled={!canToggleMonitored || isToggling}
            onPress={handleMonitorContentPress}
          >
            <Label
              kind={monitored ? kinds.DEFAULT : kinds.DISABLED}
              size={sizes.MEDIUM}
              dot={false}
              interactive={canToggleMonitored && !isToggling}
            >
              <SpinnerIcon
                name={icons.MONITORED}
                filled={monitored}
                size={12}
                isSpinning={isToggling}
              />
              {monitored ? translate('Monitored') : translate('Unmonitored')}
            </Label>
          </Link>

          <EpisodeQueueDetailsProvider contentIds={queueContentIds}>
            <ContentStatusLabel
              content={content}
              hasFile={!!contentFileId}
              gameMonitored={gameMonitored}
              gameRuntime={runtime}
            />
          </EpisodeQueueDetailsProvider>
        </div>
      </ModalHeader>

      <ModalBody ref={modalBodyRef}>
        <Tabs
          className={styles.tabs}
          selectedIndex={TABS.indexOf(currentlySelectedTab)}
          onSelect={handleTabSelect}
        >
          <div className={styles.tabBar}>
            <TabList className={styles.tabList}>
              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Details')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('History')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Search')}
              </Tab>
            </TabList>

            {currentlySelectedTab === 'search' && isInteractiveSearchOpen ? (
              <InteractiveSearchFilters
                className={styles.tabFilters}
                searchPayload={searchPayload}
                filter={filter}
                onFilterChange={setFilter}
              />
            ) : null}
          </div>

          <TabPanel>
            <div className={styles.tabContent}>
              <ContentSummary
                contentId={contentId}
                contentEntity={contentEntity}
                contentFileId={contentFileId}
                gameId={gameId}
              />
            </div>
          </TabPanel>

          <TabPanel>
            <div className={styles.tabContent}>
              <ContentHistory contentId={contentId} />
            </div>
          </TabPanel>

          <TabPanel>
            <div
              className={
                isInteractiveSearchOpen ? styles.tabContent : undefined
              }
            >
              <ContentSearch
                contentId={contentId}
                isInteractiveSearchOpen={isInteractiveSearchOpen}
                filter={filter}
                scrollerRef={modalBodyRef}
                onInteractiveSearchPress={handleInteractiveSearchPress}
                onModalClose={onModalClose}
              />
            </div>
          </TabPanel>
        </Tabs>
      </ModalBody>
    </ModalContent>
  );
}

export default ContentDetailsModalContent;
