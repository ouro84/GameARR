import translate from 'Utilities/String/translate';

export default function formatSeasonNumbers(seasonNumbers: number[]) {
  if (seasonNumbers.length === 1) {
    return translate('SeasonNumberToken', { seasonNumber: seasonNumbers[0] });
  }

  return translate('SeasonListToken', {
    seasonNumbers: seasonNumbers.join(', '),
  });
}
