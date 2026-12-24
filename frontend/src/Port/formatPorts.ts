import translate from 'Utilities/String/translate';

export default function formatPorts(platformIds: number[]) {
  if (platformIds.length === 1) {
    return translate('SeasonNumberToken', { seasonNumber: platformIds[0] });
  }

  return translate('SeasonListToken', {
    seasonNumbers: platformIds.join(', '),
  });
}
