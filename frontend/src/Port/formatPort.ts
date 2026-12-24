import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';

export default function formatSeason(
  seasonNumber: number,
  shortFormat?: boolean
) {
  return shortFormat
    ? `S${padNumber(seasonNumber, 2)}`
    : translate('SeasonNumberToken', { seasonNumber });
}
