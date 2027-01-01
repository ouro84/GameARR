import React, { useCallback, useMemo, useState } from 'react';
import HistoryDetails from 'Activity/History/Details/HistoryDetails';
import HistoryEventTypeCell from 'Activity/History/HistoryEventTypeCell';
import { useMarkAsFailed } from 'Activity/History/useHistory';
import Icon from 'Components/Icon';
import IconButton from 'Components/Link/IconButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import ContentFormats from 'Content/ContentFormats';
import ContentLanguages from 'Content/ContentLanguages';
import ContentReleaseCriteria from 'Content/ContentReleaseCriteria';
import useContent from 'Content/useContent';
import { useGame } from 'Game/useGames';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import Language from 'Language/Language';
import useGetPlatformName from 'Platform/useGetPlatformName';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import {
  ContentFileDeletedHistory,
  HistoryData,
  HistoryEventType,
} from 'typings/History';
import ReleaseCriteria from 'typings/ReleaseCriteria';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import styles from './GameHistoryRow.module.css';

interface GameHistoryRowProps {
  id: number;
  gameId: number;
  contentId: number;
  eventType: HistoryEventType;
  sourceTitle: string;
  languages?: Language[];
  criteria?: ReleaseCriteria;
  cutoffNotMet: boolean;
  customFormats?: CustomFormat[];
  date: string;
  data: HistoryData;
  downloadId?: string;
  customFormatScore: number;
}

function GameHistoryRow({
  id,
  gameId,
  contentId,
  eventType,
  sourceTitle,
  languages = [],
  criteria,
  cutoffNotMet,
  customFormats = [],
  date,
  data,
  downloadId,
  customFormatScore,
}: GameHistoryRowProps) {
  const getPlatformName = useGetPlatformName();
  const game = useGame(gameId);
  const content = useContent(contentId, 'contents');
  const { markAsFailed } = useMarkAsFailed(id, 'game');
  const [isMarkAsFailedModalOpen, setIsMarkAsFailedModalOpen] = useState(false);

  const title = useMemo(() => {
    switch (eventType) {
      case 'grabbed':
        return translate('Grabbed');
      case 'gameFolderImported':
        return translate('GameFolderImported');
      case 'downloadFolderImported':
        return translate('DownloadFolderImported');
      case 'downloadFailed':
        return translate('DownloadFailed');
      case 'contentFileDeleted':
        return (data as ContentFileDeletedHistory).reason === 'Unlinked'
          ? translate('ContentFileUnlinked')
          : translate('ContentFileDeleted');
      case 'contentFileRenamed':
        return translate('ContentFileRenamed');
      case 'downloadIgnored':
        return translate('DownloadIgnored');
      default:
        return translate('Unknown');
    }
  }, [eventType, data]);

  const handleMarkAsFailedPress = useCallback(() => {
    setIsMarkAsFailedModalOpen(true);
  }, []);

  const handleConfirmMarkAsFailed = useCallback(() => {
    markAsFailed();
    setIsMarkAsFailedModalOpen(false);
  }, [markAsFailed]);

  const handleMarkAsFailedModalClose = useCallback(() => {
    setIsMarkAsFailedModalOpen(false);
  }, []);

  if (!game || !content) {
    return null;
  }

  const detailsLabel = translate('DetailsForTitle', { title: sourceTitle });
  const markAsFailedLabel = translate('MarkAsFailedWithTitle', {
    title: sourceTitle,
  });

  return (
    <TableRow>
      <HistoryEventTypeCell eventType={eventType} data={data} />

      <TableRowCell>{getPlatformName(content.platformId)}</TableRowCell>

      <TableRowCell className={styles.sourceTitle}>{sourceTitle}</TableRowCell>

      <TableRowCell>
        <ContentLanguages languages={languages} />
      </TableRowCell>

      <TableRowCell>
        <ContentReleaseCriteria
          criteria={criteria}
          isCutoffNotMet={cutoffNotMet}
        />
      </TableRowCell>

      <TableRowCell>
        <ContentFormats formats={customFormats} />
      </TableRowCell>

      <TableRowCell>
        {formatCustomFormatScore(customFormatScore, customFormats.length)}
      </TableRowCell>

      <RelativeDateCell date={date} includeSeconds={true} includeTime={true} />

      <TableRowCell className={styles.actions}>
        <Popover
          anchor={<Icon name={icons.INFO} />}
          accessibleLabel={detailsLabel}
          title={title}
          body={
            <HistoryDetails
              eventType={eventType}
              sourceTitle={sourceTitle}
              data={data}
              downloadId={downloadId}
            />
          }
          position={tooltipPositions.LEFT}
        />

        {eventType === 'grabbed' ? (
          <IconButton
            title={markAsFailedLabel}
            aria-label={markAsFailedLabel}
            name={icons.REMOVE}
            onPress={handleMarkAsFailedPress}
          />
        ) : null}
      </TableRowCell>

      <ConfirmModal
        isOpen={isMarkAsFailedModalOpen}
        kind={kinds.DANGER}
        title={translate('MarkAsFailed')}
        message={translate('MarkAsFailedConfirmation', { sourceTitle })}
        confirmLabel={translate('MarkAsFailed')}
        onConfirm={handleConfirmMarkAsFailed}
        onCancel={handleMarkAsFailedModalClose}
      />
    </TableRow>
  );
}

export default GameHistoryRow;
