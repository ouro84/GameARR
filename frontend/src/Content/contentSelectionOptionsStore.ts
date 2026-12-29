import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';

interface ContentSelectOptions {
  sortKey: string;
  sortDirection: SortDirection;
}

const { useOptions, setSort } = createOptionsStore<ContentSelectOptions>(
  'content_selection_options',
  () => {
    return {
      sortKey: 'contentNumber',
      sortDirection: 'ascending',
    };
  }
);

export const useContentSelectionOptions = useOptions;
export const setContentSelectionSort = setSort;
