import ModelBase from 'App/ModelBase';
import Content from 'Content/Content';
import Game from 'Game/Game';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import Rejection from 'typings/Rejection';
import ReleaseCriteria from 'typings/ReleaseCriteria';

export interface InteractiveImportCommandOptions {
  path: string;
  folderName: string;
  gameId: number;
  contentIds: number[];
  releaseGroup?: string;
  languages: Language[];
  indexerFlags: number;
  downloadId?: string;
  contentFileId?: number;
}

interface InteractiveImport extends ModelBase {
  path: string;
  relativePath: string;
  folderName: string;
  name: string;
  size: number;
  releaseGroup: string;
  criteria?: ReleaseCriteria;
  languages: Language[];
  game?: Game;
  platformId: number;
  contents: Content[];
  customFormats: CustomFormat[];
  indexerFlags: number;
  rejections: Rejection[];
  contentFileId?: number;
  downloadId?: string;
}

export default InteractiveImport;
