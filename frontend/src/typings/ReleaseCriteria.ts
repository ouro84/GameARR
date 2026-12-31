import Language from 'Language/Language';
import Region from 'Region/Region';

interface ReleaseCriteria {
  languages: Language[];
  isMultiLanguage: boolean;
  regions: Region[];
  formats: string[];
  isVerifiedDump: boolean;
}

export default ReleaseCriteria;
