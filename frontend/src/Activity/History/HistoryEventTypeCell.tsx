import React from 'react';
import Icon from 'Components/Icon';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { icons, kinds } from 'Helpers/Props';
import {
  ContentFileDeletedHistory,
  GrabbedHistoryData,
  HistoryData,
  HistoryEventType,
} from 'typings/History';
import translate from 'Utilities/String/translate';
import styles from './HistoryEventTypeCell.module.css';

function getIconName(eventType: HistoryEventType, data: HistoryData) {
  switch (eventType) {
    case 'grabbed':
      return icons.DOWNLOADING;
    case 'gameFolderImported':
      return icons.DRIVE;
    case 'downloadFolderImported':
      return icons.DOWNLOADED;
    case 'downloadFailed':
      return icons.DOWNLOADING;

    case 'contentFileDeleted':
      switch ((data as ContentFileDeletedHistory).reason) {
        case 'MissingFromDisk':
          return icons.FILE_MISSING;
        case 'Unlinked':
          return icons.UNLINK;
        default:
          return icons.DELETE;
      }

    case 'contentFileRenamed':
      return icons.ORGANIZE;
    case 'downloadIgnored':
      return icons.IGNORE;
    default:
      return icons.UNKNOWN;
  }
}

function getIconKind(eventType: HistoryEventType) {
  switch (eventType) {
    case 'downloadFailed':
      return kinds.DANGER;
    default:
      return kinds.DEFAULT;
  }
}

function getTooltip(eventType: HistoryEventType, data: HistoryData) {
  switch (eventType) {
    case 'grabbed':
      return translate('ContentGrabbedTooltip', {
        indexer: (data as GrabbedHistoryData).indexer,
        downloadClient: (data as GrabbedHistoryData).downloadClient,
      });
    case 'gameFolderImported':
      return translate('GameFolderImportedTooltip');
    case 'downloadFolderImported':
      return translate('ContentImportedTooltip');
    case 'downloadFailed':
      return translate('DownloadFailedContentTooltip');

    case 'contentFileDeleted':
      switch ((data as ContentFileDeletedHistory).reason) {
        case 'MissingFromDisk':
          return translate('ContentFileMissingTooltip');
        case 'Unlinked':
          return translate('ContentFileUnlinkedTooltip');
        default:
          return translate('ContentFileDeletedTooltip');
      }

    case 'contentFileRenamed':
      return translate('ContentFileRenamedTooltip');
    case 'downloadIgnored':
      return translate('DownloadIgnoredContentTooltip');
    default:
      return translate('UnknownEventTooltip');
  }
}

interface HistoryEventTypeCellProps {
  eventType: HistoryEventType;
  data: HistoryData;
}

function HistoryEventTypeCell({ eventType, data }: HistoryEventTypeCellProps) {
  const iconName = getIconName(eventType, data);
  const iconKind = getIconKind(eventType);
  const tooltip = getTooltip(eventType, data);

  return (
    <TableRowCell className={styles.cell} title={tooltip}>
      <Icon name={iconName} kind={iconKind} size={16} />
    </TableRowCell>
  );
}

export default HistoryEventTypeCell;
