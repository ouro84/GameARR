import ModelBase from 'App/ModelBase';
import Episode from 'Episode/Episode';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Series from 'Series/Series';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';

export interface GameTitleInfo {
  title: string;
  titleWithoutYear: string;
  year: number;
  allTitles: string[];
}

export interface ParsedContentInfo {
  releaseTitle: string;
  gameTitle: string;
  gameTitleInfo: GameTitleInfo;
  quality: QualityModel;
  platformIds: number[] | undefined;
  contentNumbers: number[];
  languages: Language[];
  fullPort: boolean;
  isPartialPort: boolean;
  isMultiPort: boolean;
  isPortExtra: boolean;
  releaseHash: string;
  releaseGroup?: string;
  releaseTokens: string;
}

export interface ParseModel extends ModelBase {
  title: string;
  parsedContentInfo: ParsedContentInfo;
  game?: Series;
  contents: Episode[];
  languages?: Language[];
  customFormats?: CustomFormat[];
  customFormatScore?: number;
}
