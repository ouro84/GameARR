import ModelBase from 'App/ModelBase';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Language from 'Language/Language';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import ReleaseCriteria from './ReleaseCriteria';

interface Blocklist extends ModelBase {
  languages: Language[];
  criteria?: ReleaseCriteria;
  customFormats: CustomFormat[];
  title: string;
  date?: string;
  protocol: DownloadProtocol;
  sourceTitle: string;
  gameId?: number;
  indexer?: string;
  message?: string;
  source?: string;
}

export default Blocklist;
