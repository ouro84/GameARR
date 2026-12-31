import getRegionName from 'Region/getRegionName';
import ReleaseCriteria from 'typings/ReleaseCriteria';
import translate from 'Utilities/String/translate';

// Missing criteria mean that the release is unknown; empty criteria mean that
// the release is known, but its name says nothing.
function getReleaseCriteriaSummary(criteria: ReleaseCriteria | undefined) {
  if (!criteria) {
    return translate('Unknown');
  }

  const values = [
    ...criteria.languages.map(({ name }) => name),
    ...(criteria.isMultiLanguage ? [translate('MultiLanguages')] : []),
    ...criteria.regions.map(getRegionName),
    ...criteria.formats,
    ...(criteria.isVerifiedDump ? [translate('VerifiedDump')] : []),
  ];

  return values.join(', ') || '-';
}

export default getReleaseCriteriaSummary;
