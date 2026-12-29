import ReleaseType from 'InteractiveImport/ReleaseType';
import translate from 'Utilities/String/translate';

export default function getReleaseTypeName(
  releaseType?: ReleaseType
): string | null {
  switch (releaseType) {
    case 'singleContent':
      return translate('SingleContent');
    case 'multiContent':
      return translate('MultiContent');
    case 'fullPort':
      return translate('PortPack');
    case 'multiPort':
      return translate('MultiPortPack');
    default:
      return translate('Unknown');
  }
}
