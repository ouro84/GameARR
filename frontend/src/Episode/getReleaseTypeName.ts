import ReleaseType from 'InteractiveImport/ReleaseType';
import translate from 'Utilities/String/translate';

export default function getReleaseTypeName(
  releaseType?: ReleaseType
): string | null {
  switch (releaseType) {
    case 'singleContent':
      return translate('SingleEpisode');
    case 'multiContent':
      return translate('MultiEpisode');
    case 'fullPort':
      return translate('SeasonPack');
    case 'multiPort':
      return translate('MultiSeasonPack');
    default:
      return translate('Unknown');
  }
}
