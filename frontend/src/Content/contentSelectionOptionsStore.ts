import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';

interface ContentSelectOptions {
  sortKey: string;
  sortDirection: SortDirection;
}

const { useOptions, useOption, setOptions, setOption, setSort } =
  createOptionsStore<ContentSelectOptions>('content_selection_options', () => {
    return {
      sortKey: 'contentNumber',
      sortDirection: 'ascending',
    };
  });

export const useContentSelectionOptions = useOptions;
export const setContentSelectionOptions = setOptions;
export const useContentSelectionOption = useOption;
export const setContentSelectionOption = setOption;
export const setContentSelectionSort = setSort;
