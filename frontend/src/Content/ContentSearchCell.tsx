import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { ContentEntity } from 'Content/useContent';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import useGetPlatformName from 'Platform/useGetPlatformName';
import translate from 'Utilities/String/translate';
import ContentDetailsModal from './ContentDetailsModal';
import styles from './ContentSearchCell.module.css';

interface ContentSearchCellProps {
  contentId: number;
  contentEntity: ContentEntity;
  gameId: number;
  gameTitle: string;
  platformId: number;
  contentTitle: string;
}

function ContentSearchCell({
  contentId,
  contentEntity,
  gameId,
  gameTitle,
  platformId,
  contentTitle,
}: ContentSearchCellProps) {
  const isSearching = useCommandExecuting(CommandNames.ContentSearch, {
    contentIds: [contentId],
  });

  const executeCommand = useExecuteCommand();

  const [isDetailsModalOpen, setDetailsModalOpen, setDetailsModalClosed] =
    useModalOpenState(false);

  const platform = useGetPlatformName()(platformId);
  const automaticSearchLabel = translate('AutomaticSearchForContent', {
    gameTitle,
    platform,
    contentTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForContent', {
    gameTitle,
    platform,
    contentTitle,
  });

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.ContentSearch,
      contentIds: [contentId],
    });
  }, [contentId, executeCommand]);

  return (
    <TableRowCell className={styles.contentSearchCell}>
      <SpinnerIconButton
        name={icons.SEARCH}
        isSpinning={isSearching}
        title={automaticSearchLabel}
        aria-label={automaticSearchLabel}
        onPress={handleSearchPress}
      />

      <IconButton
        name={icons.INTERACTIVE}
        title={interactiveSearchLabel}
        aria-label={interactiveSearchLabel}
        onPress={setDetailsModalOpen}
      />

      <ContentDetailsModal
        isOpen={isDetailsModalOpen}
        contentId={contentId}
        contentEntity={contentEntity}
        gameId={gameId}
        contentTitle={contentTitle}
        selectedTab="search"
        startInteractiveSearch={true}
        onModalClose={setDetailsModalClosed}
      />
    </TableRowCell>
  );
}

export default ContentSearchCell;
