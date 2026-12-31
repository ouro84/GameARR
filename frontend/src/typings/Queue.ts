import ModelBase from 'App/ModelBase';
import Content from 'Content/Content';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import ReleaseCriteria from './ReleaseCriteria';

export type QueueTrackedDownloadStatus = 'ok' | 'warning' | 'error';

export type QueueTrackedDownloadState =
  | 'downloading'
  | 'importBlocked'
  | 'importPending'
  | 'importing'
  | 'imported'
  | 'failedPending'
  | 'failed'
  | 'ignored';

export interface StatusMessage {
  title: string;
  messages: string[];
}

export interface QueuePort {
  platformId: number;
  contentCount: number;
  contentsWithFilesCount: number;
}

interface Queue extends ModelBase {
  languages: Language[];
  criteria?: ReleaseCriteria;
  customFormats: CustomFormat[];
  customFormatScore: number;
  size: number;
  title: string;
  sizeLeft: number;
  timeLeft: string;
  estimatedCompletionTime: string;
  added?: string;
  status: string;
  trackedDownloadStatus: QueueTrackedDownloadStatus;
  trackedDownloadState: QueueTrackedDownloadState;
  statusMessages: StatusMessage[];
  errorMessage: string;
  downloadId: string;
  protocol: DownloadProtocol;
  downloadClient: string;
  outputPath: string;
  contentsWithFilesCount: number;
  gameId?: number;
  contentIds: number[];
  ports: QueuePort[];
  downloadClientHasPostImportCategory: boolean;
  contents?: Content[];
}

export default Queue;
