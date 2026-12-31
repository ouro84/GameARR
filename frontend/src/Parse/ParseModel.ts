import ModelBase from 'App/ModelBase';
import Content from 'Content/Content';
import Game from 'Game/Game';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import ReleaseCriteria from 'typings/ReleaseCriteria';

export type ContentType = 'baseGame' | 'update' | 'dlc';

export interface ParsedContentInfo {
  releaseTitle: string;
  gameTitle: string;
  criteria: ReleaseCriteria;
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
