import React, { useCallback, useState } from 'react';
import IconButton from 'Components/Link/IconButton';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Tooltip from 'Components/Tooltip/Tooltip';
import contentEntities from 'Content/contentEntities';
import ContentFormats from 'Content/ContentFormats';
import ContentLanguages from 'Content/ContentLanguages';
import ContentReleaseCriteria from 'Content/ContentReleaseCriteria';
import ContentTitleLink from 'Content/ContentTitleLink';
import PortContentNumber from 'Content/PortContentNumber';
import useContent from 'Content/useContent';
import GameTitleLink from 'Game/GameTitleLink';
import { useGame } from 'Game/useGames';
import { icons, tooltipPositions } from 'Helpers/Props';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import { HistoryData, HistoryEventType } from 'typings/History';
import ReleaseCriteria from 'typings/ReleaseCriteria';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import HistoryDetailsModal from './Details/HistoryDetailsModal';
import HistoryEventTypeCell from './HistoryEventTypeCell';
import styles from './HistoryRow.module.css';

interface HistoryRowProps {
  id: number;
  contentId: number;
  gameId: number;
  languages: Language[];
  criteria?: ReleaseCriteria;
  customFormats?: CustomFormat[];
  customFormatScore: number;
  cutoffNotMet: boolean;
  eventType: HistoryEventType;
  sourceTitle: string;
  date: string;
  data: HistoryData;
  downloadId?: string;
  isMarkingAsFailed?: boolean;
  markAsFailedError?: object;
  columns: Column[];
}

function HistoryRow(props: HistoryRowProps) {
  const {
    id,
    contentId,
    gameId,
    languages,
    criteria,
    customFormats = [],
    customFormatScore,
    cutoffNotMet,
    eventType,
    sourceTitle,
    date,
    data,
    downloadId,
    columns,
  } = props;

  const game = useGame(gameId);
  const content = useContent(contentId, 'contents');

  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);

  const handleDetailsPress = useCallback(() => {
    setIsDetailsModalOpen(true);
  }, [setIsDetailsModalOpen]);

  const handleDetailsModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, [setIsDetailsModalOpen]);

  if (!game || !content) {
    return null;
  }

  const detailsLabel = translate('DetailsForTitle', { title: sourceTitle });

  return (
    <TableRow>
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'eventType') {
          return (
            <HistoryEventTypeCell
              key={name}
              eventType={eventType}
              data={data}
            />
          );
        }

        if (name === 'games.sortTitle') {
          return (
            <TableRowCell key={name}>
              <GameTitleLink
                gameId={game.id}
                titleSlug={game.titleSlug}
                title={game.title}
              />
            </TableRowCell>
          );
        }

        if (name === 'contents.contentNumber') {
          return (
            <TableRowCell key={name}>
              <PortContentNumber
                platformId={content.platformId}
                contentNumber={content.contentNumber}
              />
            </TableRowCell>
          );
        }

        if (name === 'contents.title') {
          return (
            <TableRowCell key={name}>
              <ContentTitleLink
                contentId={contentId}
                contentEntity={contentEntities.CONTENTS}
                gameId={game.id}
                contentTitle={content.title}
              />
            </TableRowCell>
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name}>
              <ContentLanguages languages={languages} />
            </TableRowCell>
          );
        }

        if (name === 'criteria') {
          return (
            <TableRowCell key={name}>
              <ContentReleaseCriteria
                criteria={criteria}
                isCutoffNotMet={cutoffNotMet}
              />
            </TableRowCell>
          );
        }

        if (name === 'customFormats') {
          return (
            <TableRowCell key={name}>
              <ContentFormats formats={customFormats} />
            </TableRowCell>
          );
        }

        if (name === 'date') {
          return <RelativeDateCell key={name} date={date} />;
        }

        if (name === 'downloadClient') {
          const downloadClientName =
            'downloadClientName' in data ? data.downloadClientName : null;
          const downloadClient =
            'downloadClient' in data ? data.downloadClient : null;

          return (
            <TableRowCell key={name} className={styles.downloadClient}>
              {downloadClientName ?? downloadClient ?? ''}
            </TableRowCell>
          );
        }

        if (name === 'indexer') {
          return (
            <TableRowCell key={name} className={styles.indexer}>
              {'indexer' in data ? data.indexer : ''}
            </TableRowCell>
          );
        }

        if (name === 'customFormatScore') {
          return (
            <TableRowCell key={name} className={styles.customFormatScore}>
              <Tooltip
                anchor={formatCustomFormatScore(
                  customFormatScore,
                  customFormats.length
                )}
                tooltip={<ContentFormats formats={customFormats} />}
                position={tooltipPositions.BOTTOM}
              />
            </TableRowCell>
          );
        }

        if (name === 'releaseGroup') {
          return (
            <TableRowCell key={name} className={styles.releaseGroup}>
              {'releaseGroup' in data ? data.releaseGroup : ''}
            </TableRowCell>
          );
        }

        if (name === 'sourceTitle') {
          return <TableRowCell key={name}>{sourceTitle}</TableRowCell>;
        }

        if (name === 'details') {
          return (
            <TableRowCell key={name} className={styles.details}>
              <IconButton
                name={icons.INFO}
                title={detailsLabel}
                aria-label={detailsLabel}
                size={16}
                onPress={handleDetailsPress}
              />
            </TableRowCell>
          );
        }

        return null;
      })}

      <HistoryDetailsModal
        id={id}
        isOpen={isDetailsModalOpen}
        eventType={eventType}
        sourceTitle={sourceTitle}
        data={data}
        downloadId={downloadId}
        onModalClose={handleDetailsModalClose}
      />
    </TableRow>
  );
}

export default HistoryRow;
