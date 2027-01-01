import React, { useCallback, useEffect, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import ContentTitleLink from 'Content/ContentTitleLink';
import GameHistoryModal from 'Game/History/GameHistoryModal';
import PortInteractiveSearchModal from 'Game/Search/PortInteractiveSearchModal';
import { useGame, useTogglePortMonitored } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageContentsOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import translate from 'Utilities/String/translate';
import GameContentRow from './GameContentRow';
import GameDlcRow from './GameDlcRow';
import { GamePort } from './getGamePorts';
import styles from './GamePorts.module.css';

interface GamePortRowProps {
  port: GamePort;
}

function GamePortRow({ port }: GamePortRowProps) {
  const { platform, content, dlcs } = port;
  const { gameId, platformId, monitored } = content;
  const { monitored: gameMonitored } = useGame(gameId)!;

  const [isExpanded, setIsExpanded] = useState(false);
  const [openModal, setOpenModal] = useState<
    'search' | 'rename' | 'files' | 'history' | null
  >(null);

  const executeCommand = useExecuteCommand();
  const isSearching = useCommandExecuting(CommandNames.PortSearch, {
    gameId,
    platformId,
  });
  const { togglePortMonitored, isTogglingPortMonitored } =
    useTogglePortMonitored(gameId);

  const contents = [port, ...dlcs].map((item) => item.content);
  const hasFiles = contents.some(({ contentFileId }) => !!contentFileId);
  const canSearch = gameMonitored && contents.some((c) => c.monitored);
  const canToggleMonitored = gameMonitored || monitored;
  const dlcCount = translate('DlcCount', { count: dlcs.length });

  const handleMonitorPress = useCallback(
    (value: boolean) => {
      togglePortMonitored({ platformId, monitored: value });
    },
    [platformId, togglePortMonitored]
  );

  const handleSearchPress = useCallback(() => {
    executeCommand({ name: CommandNames.PortSearch, gameId, platformId });
  }, [gameId, platformId, executeCommand]);

  const handleExpandPress = useCallback(() => {
    setIsExpanded((value) => !value);
  }, []);

  const handleModalClose = useCallback(() => {
    setOpenModal(null);
  }, []);

  // Nothing is left to rename or manage once the last file is deleted
  useEffect(() => {
    if (!hasFiles) {
      setOpenModal((modal) =>
        modal === 'rename' || modal === 'files' ? null : modal
      );
    }
  }, [hasFiles]);

  return (
    <>
      <GameContentRow
        item={port}
        name={
          <>
            <div className={styles.platform}>
              <ContentTitleLink
                contentId={content.id}
                gameId={gameId}
                contentTitle={content.title}
                contentEntity="contents"
                linkText={platform}
              />
            </div>

            {dlcs.length ? (
              <Link
                className={styles.dlcButton}
                aria-label={`${dlcCount}, ${platform}`}
                aria-expanded={isExpanded}
                onPress={handleExpandPress}
              >
                {dlcCount}
                <Icon name={isExpanded ? icons.COLLAPSE : icons.EXPAND} />
              </Link>
            ) : null}
          </>
        }
        monitorButton={
          <MonitorToggleButton
            monitored={monitored}
            size={18}
            title={
              canToggleMonitored
                ? translate(monitored ? 'StopMonitoringPort' : 'MonitorPort', {
                    port: platform,
                  })
                : undefined
            }
            isDisabled={!canToggleMonitored}
            isSaving={isTogglingPortMonitored}
            onPress={handleMonitorPress}
          />
        }
        menuLabel={translate('PortActions', { port: platform })}
        searchActions={[
          {
            icon: icons.SEARCH,
            text: translate('Search'),
            label: translate(
              canSearch
                ? 'SearchForMonitoredContentsInPort'
                : 'NoMonitoredContentsInPort',
              { port: platform }
            ),
            isDisabled: !canSearch,
            isSpinning: isSearching,
            onPress: handleSearchPress,
          },
          {
            icon: icons.INTERACTIVE,
            text: translate('InteractiveSearch'),
            label: translate('InteractiveSearchForPort', { port: platform }),
            onPress: () => setOpenModal('search'),
          },
        ]}
        menuActions={[
          {
            icon: icons.HISTORY,
            text: translate('History'),
            label: translate('ViewHistoryForPort', { port: platform }),
            onPress: () => setOpenModal('history'),
          },
          {
            icon: icons.ORGANIZE,
            text: translate('PreviewRename'),
            label: translate('PreviewRenameForPort', { port: platform }),
            isDisabled: !hasFiles,
            onPress: () => setOpenModal('rename'),
          },
          {
            icon: icons.CONTENT_FILE,
            text: translate('ManageContents'),
            label: translate('ManageContentFilesForPort', { port: platform }),
            isDisabled: !hasFiles,
            onPress: () => setOpenModal('files'),
          },
        ]}
      />

      {isExpanded
        ? dlcs.map((dlc) => (
            <GameDlcRow key={dlc.id} dlc={dlc} platform={platform} />
          ))
        : null}

      <PortInteractiveSearchModal
        isOpen={openModal === 'search'}
        contentCount={contents.length}
        gameId={gameId}
        platformId={platformId}
        onModalClose={handleModalClose}
      />

      <OrganizePreviewModal
        isOpen={openModal === 'rename'}
        gameId={gameId}
        platformId={platformId}
        onModalClose={handleModalClose}
      />

      <InteractiveImportModal
        isOpen={openModal === 'files'}
        gameId={gameId}
        platformId={platformId}
        title={platform}
        optionsStore={manageContentsOptionsStore}
        showGame={false}
        allowGameChange={false}
        showDelete={true}
        showImportMode={false}
        modalTitle={translate('ManageContents')}
        onModalClose={handleModalClose}
      />

      <GameHistoryModal
        isOpen={openModal === 'history'}
        gameId={gameId}
        platformId={platformId}
        onModalClose={handleModalClose}
      />
    </>
  );
}

export default GamePortRow;
