import translate from 'Utilities/String/translate';

export default function formatPorts(platformIds: number[]) {
  if (platformIds.length === 1) {
    return translate('PortNumberToken', { platformId: platformIds[0] });
  }

  return translate('PortListToken', {
    platformIds: platformIds.join(', '),
  });
}
