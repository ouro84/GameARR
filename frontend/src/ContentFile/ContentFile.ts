import ModelBase from 'App/ModelBase';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import ReleaseCriteria from 'typings/ReleaseCriteria';

export interface ContentFile extends ModelBase {
  gameId: number;
  platformId: number;
  relativePath: string;
  path: string;
  size: number;
  dateAdded: string;
  sceneName: string;
  releaseGroup: string;
  languages: Language[];
  criteria?: ReleaseCriteria;
  customFormats: CustomFormat[];
  customFormatScore: number;
  indexerFlags: number;
  cutoffNotMet: boolean;
}
