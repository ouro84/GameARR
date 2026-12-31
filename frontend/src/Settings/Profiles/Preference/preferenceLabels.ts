import {
  PreferenceItem,
  PreferredFormat,
  PreferredLanguage,
  PreferredRegion,
} from 'Platform/usePlatforms';
import getRegionName from 'Region/getRegionName';
import translate from 'Utilities/String/translate';

const MAX_SUMMARY_LABELS = 6;

export const getLanguageLabel = ({ language }: PreferredLanguage) =>
  language.name;

export const getRegionLabel = ({ region }: PreferredRegion) =>
  getRegionName(region);

export const getFormatLabel = ({ format }: PreferredFormat) => format;

// The allowed values of a list, cut short when there are too many for a card
export const getAllowedSummary = <T extends PreferenceItem>(
  items: T[],
  getLabel: (item: T) => string
) => {
  const labels = items.filter(({ allowed }) => allowed).map(getLabel);
  const summary = labels.slice(0, MAX_SUMMARY_LABELS).join(', ');
  const count = labels.length - MAX_SUMMARY_LABELS;

  return count > 0
    ? `${summary} ${translate('ShowMoreCount', { count })}`
    : summary;
};
