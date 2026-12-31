import {
  createOptionsStore,
  PageableOptions,
} from 'Helpers/Hooks/useOptionsStore';
import translate from 'Utilities/String/translate';

const { useOptions, useOption, setOptions, setOption, setSort } =
  createOptionsStore<PageableOptions>('missing_options', () => {
    return {
      pageSize: 20,
      selectedFilterKey: 'monitored',
      sortKey: 'contents.releaseDate',
      sortDirection: 'descending',
      columns: [
        {
          name: 'games.sortTitle',
          label: () => translate('GameTitle'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'contents.contentNumber',
          label: () => translate('Platform'),
          isVisible: true,
        },
        {
          name: 'contents.title',
          label: () => translate('ContentTitle'),
          isVisible: true,
        },
        {
          name: 'contents.releaseDate',
          label: () => translate('ReleaseDate'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'contents.lastSearchTime',
          label: () => translate('LastSearched'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'status',
          label: () => translate('Status'),
          isVisible: true,
        },
        {
          name: 'actions',
          label: '',
          columnLabel: () => translate('Actions'),
          isVisible: true,
          isModifiable: 'onlyPosition',
        },
      ],
    };
  });

export const useMissingOptions = useOptions;
export const setMissingOptions = setOptions;
export const useMissingOption = useOption;
export const setMissingOption = setOption;
export const setMissingSort = setSort;
