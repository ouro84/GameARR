import ModelBase from 'App/ModelBase';
import ImportMode from 'InteractiveImport/ImportMode';
import { InteractiveImportCommandOptions } from 'InteractiveImport/InteractiveImport';

export type CommandStatus =
  | 'queued'
  | 'started'
  | 'completed'
  | 'failed'
  | 'aborted'
  | 'cancelled'
  | 'orphaned';

export type CommandResult = 'unknown' | 'successful' | 'unsuccessful';
export type CommandPriority = 'low' | 'normal' | 'high';

// Base command body with common properties
export interface BaseCommandBody {
  sendUpdatesToClient: boolean;
  updateScheduledTask: boolean;
  completionMessage: string;
  requiresDiskAccess: boolean;
  isExclusive: boolean;
  isLongRunning: boolean;
  name: string;
  lastExecutionTime: string;
  lastStartTime: string;
  trigger: string;
  suppressMessages: boolean;
}

// Specific command body interfaces
export interface GameCommandBody extends BaseCommandBody {
  gameId: number;
}

export interface MultipleSeriesCommandBody extends BaseCommandBody {
  seriesIds: number[];
}

export interface MultipleGameCommandBody extends BaseCommandBody {
  gameIds: number[];
}

export interface PortCommandBody extends BaseCommandBody {
  gameId: number;
  platformId: number;
}

export interface ContentCommandBody extends BaseCommandBody {
  contentIds: number[];
}

export interface MissingSearchCommandBody extends BaseCommandBody {
  gameId?: number;
  monitored: boolean;
  gameIds: number[];
  qualityProfileIds: number[];
  gameTags: number[];
}

export interface CutoffUnmetSearchCommandBody extends MissingSearchCommandBody {
  quality: number[];
}

export interface RenameFilesCommandBody extends BaseCommandBody {
  seriesId: number;
  files: number[];
}

export interface MoveSeriesCommandBody extends BaseCommandBody {
  gameId: number;
  sourcePath: string;
  destinationPath: string;
}

export interface DownloadsScanCommandBody extends BaseCommandBody {
  path?: string;
  downloadClientId?: string;
  importMode: Exclude<ImportMode, 'chooseImportMode'>;
}

export interface ManualImportCommandBody extends BaseCommandBody {
  files: InteractiveImportCommandOptions[];
  importMode: Exclude<ImportMode, 'chooseImportMode'>;
}

export type CommandBody =
  | GameCommandBody
  | MultipleSeriesCommandBody
  | MultipleGameCommandBody
  | PortCommandBody
  | ContentCommandBody
  | MissingSearchCommandBody
  | CutoffUnmetSearchCommandBody
  | RenameFilesCommandBody
  | MoveSeriesCommandBody
  | DownloadsScanCommandBody
  | ManualImportCommandBody
  | BaseCommandBody;

// Simplified interface for creating new commands
export interface NewCommandBody {
  name: string;
  priority?: CommandPriority;
  gameId?: number;
  gameIds?: number[];
  seriesId?: number;
  seriesIds?: number[];
  platformId?: number;
  contentIds?: number[];
  files?: number[] | InteractiveImportCommandOptions[];
  destinationPath?: string;
  [key: string]: string | number | boolean | number[] | object | undefined;
}

export interface CommandBodyMap {
  RefreshGame: MultipleGameCommandBody;
  GameSearch: GameCommandBody;
  PortSearch: PortCommandBody;
  ContentSearch: ContentCommandBody;
  MissingContentSearch: MissingSearchCommandBody;
  CutoffUnmetContentSearch: CutoffUnmetSearchCommandBody;
  RenameFiles: RenameFilesCommandBody;
  RenameSeries: MultipleSeriesCommandBody;
  MoveGame: MoveSeriesCommandBody;
  ManualImport: ManualImportCommandBody;
  DownloadedEpisodesScan: DownloadsScanCommandBody;
  RssSync: BaseCommandBody;
  ApplicationUpdate: BaseCommandBody;
  Backup: BaseCommandBody;
  ClearBlocklist: BaseCommandBody;
  ClearLog: BaseCommandBody;
  DeleteLogFiles: BaseCommandBody;
  DeleteUpdateLogFiles: BaseCommandBody;
  RefreshMonitoredDownloads: BaseCommandBody;
  ResetApiKey: BaseCommandBody;
  ResetQualityDefinitions: BaseCommandBody;
}

export type CommandBodyForName<T extends keyof CommandBodyMap> =
  CommandBodyMap[T];

interface Command extends ModelBase {
  name: string;
  commandName: string;
  message: string;
  body: CommandBody;
  priority: CommandPriority;
  status: CommandStatus;
  result: CommandResult;
  queued: string;
  started: string;
  ended: string;
  duration: string;
  trigger: string;
  stateChangeTime: string;
  sendUpdatesToClient: boolean;
  updateScheduledTask: boolean;
  lastExecutionTime: string;
}

export default Command;
