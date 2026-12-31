import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import ContentDetailsModal from 'Content/ContentDetailsModal';
import ContentTitleLink from 'Content/ContentTitleLink';
import { getQueryKey, useToggleContentsMonitored } from 'Content/useContent';
import { useGame } from 'Game/useGames';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import GameContentRow from './GameContentRow';
import { GameContent } from './getGamePorts';

interface GameDlcRowProps {
  dlc: GameContent;
  platform: string;
}

function GameDlcRow({ dlc, platform }: GameDlcRowProps) {
  const { id, gameId, title, monitored } = dlc.content;
  const { title: gameTitle, monitored: gameMonitored } = useGame(gameId)!;

  const [isSearchModalOpen, setSearchModalOpen, setSearchModalClosed] =
    useModalOpenState(false);

  const executeCommand = useExecuteCommand();
  const isSearching = useCommandExecuting(CommandNames.ContentSearch, {
    contentIds: [id],
  });
  const { toggleContentsMonitored, isToggling } = useToggleContentsMonitored(
    getQueryKey('contents')!
  );

  const canToggleMonitored = gameMonitored || monitored;
  const labelTokens = { gameTitle, platform, contentTitle: title };

  const handleMonitorPress = useCallback(
    (value: boolean) => {
      toggleContentsMonitored({ contentIds: [id], monitored: value });
    },
    [id, toggleContentsMonitored]
  );

  const handleSearchPress = useCallback(() => {
    executeCommand({ name: CommandNames.ContentSearch, contentIds: [id] });
  }, [id, executeCommand]);

  return (
    <>
      <GameContentRow
        item={dlc}
        isDlc={true}
        name={
          <ContentTitleLink
            contentId={id}
            gameId={gameId}
            contentTitle={title}
            contentEntity="contents"
          />
        }
        monitorButton={
          <MonitorToggleButton
            monitored={monitored}
            size={18}
            title={
              canToggleMonitored
                ? translate(monitored ? 'StopMonitoringPort' : 'MonitorPort', {
                    port: title,
                  })
                : undefined
            }
            isDisabled={!canToggleMonitored}
            isSaving={isToggling}
            onPress={handleMonitorPress}
          />
        }
        menuLabel={translate('PortActions', { port: title })}
        searchActions={[
          {
            icon: icons.SEARCH,
            text: translate('Search'),
            label: translate('AutomaticSearchForContent', labelTokens),
            isSpinning: isSearching,
            onPress: handleSearchPress,
          },
          {
            icon: icons.INTERACTIVE,
            text: translate('InteractiveSearch'),
            label: translate('InteractiveSearchForContent', labelTokens),
            onPress: setSearchModalOpen,
          },
        ]}
      />

      <ContentDetailsModal
        isOpen={isSearchModalOpen}
        contentId={id}
        contentEntity="contents"
        gameId={gameId}
        contentTitle={title}
        selectedTab="search"
        startInteractiveSearch={true}
        onModalClose={setSearchModalClosed}
      />
    </>
  );
}

export default GameDlcRow;
