import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import ReleaseCriteria from './ReleaseCriteria';

export type HistoryEventType =
  | 'grabbed'
  | 'gameFolderImported'
  | 'downloadFolderImported'
  | 'downloadFailed'
  | 'contentFileDeleted'
  | 'contentFileRenamed'
  | 'downloadIgnored';

export interface GrabbedHistoryData {
  indexer: string;
  nzbInfoUrl: string;
  releaseGroup: string;
  age: string;
  ageHours: string;
  ageMinutes: string;
  publishedDate: string;
  downloadClient: string;
  downloadClientName: string;
  size: string;
  downloadUrl: string;
  guid: string;
  protocol: string;
  customFormatScore?: string;
  gameMatchType: string;
  releaseSource: string;
  indexerFlags: string;
}

export interface DownloadFailedHistory {
  message: string;
  indexer?: string;
  source?: string;
}

export interface DownloadFolderImportedHistory {
  customFormatScore?: string;
  downloadClient: string;
  downloadClientName: string;
  droppedPath: string;
  importedPath: string;
  size: string;
}

export interface ContentFileDeletedHistory {
  customFormatScore?: string;
  reason: 'Manual' | 'MissingFromDisk' | 'Unlinked' | 'Upgrade';
  size: string;
}

export interface ContentFileRenamedHistory {
  sourcePath: string;
  sourceRelativePath: string;
  path: string;
  relativePath: string;
}

export interface DownloadIgnoredHistory {
  message: string;
}

export type HistoryData =
  | GrabbedHistoryData
  | DownloadFailedHistory
  | DownloadFolderImportedHistory
  | ContentFileDeletedHistory
  | ContentFileRenamedHistory
  | DownloadIgnoredHistory;

export default interface History {
  contentId: number;
  gameId: number;
  sourceTitle: string;
  languages: Language[];
  criteria?: ReleaseCriteria;
  customFormats: CustomFormat[];
  customFormatScore: number;
  cutoffNotMet: boolean;
  date: string;
  downloadId: string;
  eventType: HistoryEventType;
  data: HistoryData;
  id: number;
}
