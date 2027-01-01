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

export type CommandResult =
  | 'unknown'
  | 'successful'
  | 'unsuccessful'
  | 'indeterminate';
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

export interface WantedContentSearchCommandBody extends BaseCommandBody {
  gameId?: number;
  monitored: boolean;
  gameIds: number[];
  gameTags: number[];
}

export interface RenameFilesCommandBody extends BaseCommandBody {
  gameId: number;
  files: number[];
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

// The Game chosen for an element of the folder of a platform, then what became of it
export interface LibraryImportCommandElement {
  platformId: number;
  name: string;
  igdbId: number;
  result: 'pending' | 'imported' | 'failed';
  reason?: string | null;
}

export interface LibraryImportCommandBody extends BaseCommandBody {
  elements: LibraryImportCommandElement[];
}

export type CommandBody =
  | GameCommandBody
  | MultipleGameCommandBody
  | PortCommandBody
  | ContentCommandBody
  | WantedContentSearchCommandBody
  | RenameFilesCommandBody
  | DownloadsScanCommandBody
  | ManualImportCommandBody
  | LibraryImportCommandBody
  | BaseCommandBody;

// Simplified interface for creating new commands
export interface NewCommandBody {
  name: string;
  priority?: CommandPriority;
  gameId?: number;
  gameIds?: number[];
  platformId?: number;
  contentIds?: number[];
  files?: number[] | InteractiveImportCommandOptions[];
  elements?: Omit<LibraryImportCommandElement, 'result' | 'reason'>[];
  [key: string]: string | number | boolean | number[] | object | undefined;
}

export interface CommandBodyMap {
  RefreshGame: MultipleGameCommandBody;
  GameSearch: GameCommandBody;
  PortSearch: PortCommandBody;
  ContentSearch: ContentCommandBody;
  MissingContentSearch: WantedContentSearchCommandBody;
  CutoffUnmetContentSearch: WantedContentSearchCommandBody;
  RenameFiles: RenameFilesCommandBody;
  RenameGames: MultipleGameCommandBody;
  LibraryImport: LibraryImportCommandBody;
  ManualImport: ManualImportCommandBody;
  DownloadedContentsScan: DownloadsScanCommandBody;
  RssSync: BaseCommandBody;
  Backup: BaseCommandBody;
  ClearBlocklist: BaseCommandBody;
  ClearLog: BaseCommandBody;
  DeleteLogFiles: BaseCommandBody;
  RefreshMonitoredDownloads: BaseCommandBody;
  ResetApiKey: BaseCommandBody;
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
