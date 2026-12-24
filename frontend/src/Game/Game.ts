import ModelBase from 'App/ModelBase';
import ReleaseType from 'InteractiveImport/ReleaseType';
import Language from 'Language/Language';
import Quality from 'Quality/Quality';

export type GameMonitor =
  | 'all'
  | 'future'
  | 'missing'
  | 'existing'
  | 'recent'
  | 'none';

export type GameStatus = 'continuing' | 'ended' | 'upcoming' | 'deleted';

export type MonitorNewItems = 'all' | 'none';

export type CoverType = 'poster' | 'banner' | 'fanart' | 'season';

export interface Image {
  coverType: CoverType;
  url: string;
  remoteUrl: string;
}

export interface Statistics {
  portCount: number;
  contentCount: number;
  contentFileCount: number;
  percentOfContents: number;
  previousAiring?: Date;
  releaseGroups: string[];
  releaseTypes: ReleaseType[];
  contentFileQualities: Quality[];
  sizeOnDisk: number;
  totalContentCount: number;
  monitoredContentCount: number;
}

export interface Port {
  monitored: boolean;
  platformId: number;
  statistics: Statistics;
  title?: string;
}

export interface Ratings {
  votes: number;
  value: number;
}

export interface GameAddOptions {
  monitor: GameMonitor;
  searchForMissingContents: boolean;
  searchForCutoffUnmetContents: boolean;
}

export interface Translation {
  language: Language;
  title: string;
  overview: string;
}

interface Game extends ModelBase {
  added: string;
  certification: string;
  cleanTitle: string;
  ended: boolean;
  firstAired?: string;
  lastAired?: string;
  genres: string[];
  images: Image[];
  imdbId?: string;
  monitored: boolean;
  monitorNewItems: MonitorNewItems;
  network: string;
  originalCountry: string;
  originalLanguage: Language;
  language: Language;
  overview: string;
  path: string;
  pendingPath?: string;
  previousAiring?: string;
  nextAiring?: string;
  qualityProfileId: number;
  ratings: Ratings;
  rootFolderPath: string;
  runtime: number;
  seasonFolder: boolean;
  ports: Port[];
  sortTitle: string;
  statistics?: Statistics;
  status: GameStatus;
  tags: number[];
  title: string;
  originalTitle?: string;
  titleSlug: string;
  tvdbId: number;
  tvMazeId: number;
  tvRageId: number;
  tmdbId: number;
  translations: Translation[];
  year: number;
  addOptions: GameAddOptions;
}

export default Game;
