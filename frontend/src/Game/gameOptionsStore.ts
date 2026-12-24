import Column from 'Components/Table/Column';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import translate from 'Utilities/String/translate';

export type ShowStatusMode = 'deleted' | 'continuing' | 'upcoming' | 'ended';

export interface GameOptions {
  selectedFilterKey: string | number;
  sortKey: string;
  sortDirection: 'ascending' | 'descending';
  view: string;
  columns: Column[];
  posterOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showTitle: boolean;
    showMonitored: boolean;
    showQualityProfile: boolean;
    showTags: boolean;
    showSearchAction: boolean;
    showStatuses: ShowStatusMode[];
  };
  overviewOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showMonitored: boolean;
    showNetwork: boolean;
    showQualityProfile: boolean;
    showPreviousAiring: boolean;
    showAdded: boolean;
    showSeasonCount: boolean;
    showPath: boolean;
    showSizeOnDisk: boolean;
    showTags: boolean;
    showSearchAction: boolean;
  };
  tableOptions: {
    showBanners: boolean;
    showSearchAction: boolean;
  };
  deleteOptions: {
    addImportListExclusion: boolean;
  };
}

const { useOptions, useOption, setOptions, setOption, setSort, getOptions } =
  createOptionsStore<GameOptions>('series_options', () => {
    return {
      selectedFilterKey: 'all',
      sortKey: 'sortTitle',
      sortDirection: 'ascending',
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      view: 'posters',
      posterOptions: {
        detailedProgressBar: true,
        size: 'large',
        showTitle: false,
        showMonitored: true,
        showQualityProfile: true,
        showTags: false,
        showSearchAction: false,
        showStatuses: ['deleted'],
      },
      overviewOptions: {
        detailedProgressBar: true,
        size: 'medium',
        showMonitored: true,
        showNetwork: true,
        showQualityProfile: true,
        showPreviousAiring: false,
        showAdded: false,
        showSeasonCount: true,
        showPath: false,
        showSizeOnDisk: false,
        showTags: false,
        showSearchAction: false,
      },
      tableOptions: {
        showBanners: false,
        showSearchAction: false,
      },
      deleteOptions: {
        addImportListExclusion: false,
      },
      columns: [
        {
          name: 'status',
          label: '',
          columnLabel: () => translate('Status'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'sortTitle',
          label: () => translate('SeriesTitle'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'network',
          label: () => translate('Network'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'qualityProfileId',
          label: () => translate('QualityProfile'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'nextAiring',
          label: () => translate('NextAiring'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'previousAiring',
          label: () => translate('PreviousAiring'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalCountry',
          label: () => translate('OriginalCountry'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalLanguage',
          label: () => translate('OriginalLanguage'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'added',
          label: () => translate('Added'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'seasonCount',
          label: () => translate('Seasons'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'seasonFolder',
          label: () => translate('SeasonFolder'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'episodeProgress',
          label: () => translate('Episodes'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'episodeCount',
          label: () => translate('EpisodeCount'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'year',
          label: () => translate('Year'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'path',
          label: () => translate('Path'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'sizeOnDisk',
          label: () => translate('SizeOnDisk'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'averageSizePerEpisode',
          label: () => translate('AverageSize'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'genres',
          label: () => translate('Genres'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'ratings',
          label: () => translate('Rating'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'certification',
          label: () => translate('Certification'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseGroups',
          label: () => translate('ReleaseGroups'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseTypes',
          label: () => translate('ReleaseTypes'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'episodeFileQualities',
          label: () => translate('ContentFileQualities'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'tags',
          label: () => translate('Tags'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'monitorNewItems',
          label: () => translate('MonitorNewSeasons'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'language',
          label: () => translate('Language'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'actions',
          label: '',
          columnLabel: () => translate('Actions'),
          isVisible: true,
          isModifiable: 'disabled',
        },
      ],
    };
  });

export const useGameOptions = useOptions;
export const setGameOptions = setOptions;
export const useGameOption = useOption;
export const setGameOption = setOption;
export const setGameSort = setSort;

export const useGamePosterOptions = () => useOption('posterOptions');

export const setGamePosterOptions = (
  options: Partial<GameOptions['posterOptions']>
) => {
  const currentOptions = getOptions().posterOptions;
  setGameOption('posterOptions', { ...currentOptions, ...options });
};

export const useGameOverviewOptions = () => useOption('overviewOptions');

export const setGameOverviewOptions = (
  options: Partial<GameOptions['overviewOptions']>
) => {
  const currentOptions = getOptions().overviewOptions;
  setGameOption('overviewOptions', { ...currentOptions, ...options });
};

export const useGameTableOptions = () => useOption('tableOptions');

export const setGameTableOptions = (
  options: Partial<GameOptions['tableOptions']>
) => {
  const currentOptions = getOptions().tableOptions;
  setGameOption('tableOptions', { ...currentOptions, ...options });
};

export const useGameDeleteOptions = () => useOption('deleteOptions');

export const setGameDeleteOptions = (
  options: Partial<GameOptions['deleteOptions']>
) => {
  const currentOptions = getOptions().deleteOptions;
  setGameOption('deleteOptions', { ...currentOptions, ...options });
};
