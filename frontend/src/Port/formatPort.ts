import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';

export default function formatPort(platformId: number, shortFormat?: boolean) {
  return shortFormat
    ? `S${padNumber(platformId, 2)}`
    : translate('SeasonNumberToken', { seasonNumber: platformId });
}
