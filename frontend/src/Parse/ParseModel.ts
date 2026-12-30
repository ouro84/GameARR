import ModelBase from 'App/ModelBase';
import Content from 'Content/Content';
import Game from 'Game/Game';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';

export type Region =
  | 'unknown'
  | 'europe'
  | 'usa'
  | 'japan'
  | 'world'
  | 'france'
  | 'germany'
  | 'spain'
  | 'italy'
  | 'unitedKingdom'
  | 'australia'
  | 'korea'
  | 'china'
  | 'brazil';

export type ContentType = 'baseGame' | 'update' | 'dlc';

export interface ParsedContentInfo {
  releaseTitle: string;
  gameTitle: string;
  quality: QualityModel;
  regions: Region[];
  languages: Language[];
  isMultiLanguage: boolean;
  formats: string[];
  version?: string;
  contents: ContentType[];
  releaseGroup?: string;
}

export interface ParseModel extends ModelBase {
  title: string;
  parsedContentInfo: ParsedContentInfo;
  platformName?: string;
  game?: Game;
  contents: Content[];
  languages?: Language[];
  customFormats?: CustomFormat[];
  customFormatScore?: number;
}
