import translate from 'Utilities/String/translate';
import Region from './Region';

function getRegionName(region: Region) {
  switch (region) {
    case 'europe':
      return translate('RegionEurope');
    case 'usa':
      return translate('RegionUsa');
    case 'japan':
      return translate('RegionJapan');
    case 'world':
      return translate('RegionWorld');
    case 'france':
      return translate('RegionFrance');
    case 'germany':
      return translate('RegionGermany');
    case 'spain':
      return translate('RegionSpain');
    case 'italy':
      return translate('RegionItaly');
    case 'unitedKingdom':
      return translate('RegionUnitedKingdom');
    case 'australia':
      return translate('RegionAustralia');
    case 'korea':
      return translate('RegionKorea');
    case 'china':
      return translate('RegionChina');
    case 'brazil':
      return translate('RegionBrazil');
    default:
      return translate('Unknown');
  }
}

export default getRegionName;
