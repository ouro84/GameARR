import { FilterBuilderTag } from 'Components/Filter/Builder/FilterBuilderRowValue';
import { SelectedFilterKey } from 'Components/Filter/Filter';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import InteractiveSearchPayload from './InteractiveSearchPayload';

export interface ReleaseOptions {
  contentSelectedFilterKey: SelectedFilterKey;
  portSelectedFilterKey: SelectedFilterKey;
  rejectionFilterTags: FilterBuilderTag<string, string>[];
}

const { useOption, getOptions, getOption, setOptions, setOption } =
  createOptionsStore<ReleaseOptions>(
    'release_options',
    () => {
      return {
        contentSelectedFilterKey: 'all',
        portSelectedFilterKey: 'port-pack',
        rejectionFilterTags: [],
      };
    },
    {
      version: 2,
      // Options stored by an earlier version fall back to the defaults
      migrate: () => ({} as ReleaseOptions),
    }
  );

export const getReleaseOptions = getOptions;
export const setReleaseOptions = setOptions;
export const useReleaseOption = useOption;
export const getReleaseOption = getOption;
export const setReleaseOption = setOption;

export const getSelectedFilterKeyOption = (payload: InteractiveSearchPayload) =>
  'gameId' in payload
    ? ('portSelectedFilterKey' as const)
    : ('contentSelectedFilterKey' as const);
