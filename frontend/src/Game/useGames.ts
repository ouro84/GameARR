import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import { useCallback, useMemo } from 'react';
import { FilterBuilderTag } from 'Components/Filter/Builder/FilterBuilderRowValue';
import { Filter, FilterBuilderProp } from 'Filters/Filter';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import {
  filterBuilderTypes,
  filterBuilderValueTypes,
  sortDirections,
} from 'Helpers/Props';
import { FilterType } from 'Helpers/Props/filterTypes';
import getFilterTypePredicate from 'Helpers/Props/getFilterTypePredicate';
import { SortDirection } from 'Helpers/Props/sortDirections';
import sortByProp from 'Utilities/Array/sortByProp';
import dateFilterPredicate from 'Utilities/Date/dateFilterPredicate';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import translate from 'Utilities/String/translate';
import Game, { Port, Statistics } from './Game';
import { useGameOptions } from './gameOptionsStore';

export const FILTERS: Filter[] = [
  {
    key: 'all',
    label: () => translate('All'),
    filters: [],
  },
  {
    key: 'monitored',
    label: () => translate('MonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [true],
        type: 'equal',
      },
    ],
  },
  {
    key: 'unmonitored',
    label: () => translate('UnmonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [false],
        type: 'equal',
      },
    ],
  },
  {
    key: 'continuing',
    label: () => translate('ContinuingOnly'),
    filters: [
      {
        key: 'status',
        value: 'continuing',
        type: 'equal',
      },
    ],
  },
  {
    key: 'ended',
    label: () => translate('EndedOnly'),
    filters: [
      {
        key: 'status',
        value: 'ended',
        type: 'equal',
      },
    ],
  },
  {
    key: 'missing',
    label: () => translate('MissingEpisodes'),
    filters: [
      {
        key: 'missing',
        value: [true],
        type: 'equal',
      },
    ],
  },
];

const SORT_PREDICATES = {
  status: (item: Game, _: SortDirection) => {
    let result = 0;

    if (item.monitored) {
      result += 2;
    }

    if (item.status === 'continuing') {
      result++;
    }

    return result;
  },

  sizeOnDisk: (item: Game, _: SortDirection) => {
    return item.statistics?.sizeOnDisk ?? 0;
  },

  averageSizePerEpisode: (item: Game, _: SortDirection) => {
    const contentFileCount = item.statistics?.contentFileCount ?? 0;

    return contentFileCount > 0
      ? (item.statistics?.sizeOnDisk ?? 0) / contentFileCount
      : 0;
  },

  network: (item: Game, _: SortDirection) => {
    const { network } = item;

    return network?.toLowerCase() ?? '';
  },

  nextAiring: (item: Game, direction: SortDirection) => {
    const { nextAiring } = item;

    if (nextAiring) {
      return moment(nextAiring).unix();
    }

    return direction === sortDirections.DESCENDING ? 0 : Number.MAX_VALUE;
  },

  previousAiring: (item: Game, direction: SortDirection) => {
    const { previousAiring } = item;

    if (previousAiring) {
      return moment(previousAiring).unix();
    }

    return direction === sortDirections.DESCENDING
      ? Number.MAX_VALUE * -1
      : Number.MAX_VALUE;
  },

  episodeProgress: (item: Game, _: SortDirection) => {
    const statistics = item.statistics;

    const contentCount = statistics?.contentCount ?? 0;
    const contentFileCount = statistics?.contentFileCount ?? 0;

    const progress = contentCount
      ? (contentFileCount / contentCount) * 100
      : 100;

    return progress + contentCount / 1000000;
  },

  episodeCount: (item: Game, _: SortDirection) => {
    return item.statistics?.totalContentCount ?? 0;
  },

  seasonCount: (item: Game, _: SortDirection) => {
    return item.statistics?.portCount ?? 0;
  },

  originalLanguage: (item: Game, _: SortDirection) => {
    const { originalLanguage } = item;

    return originalLanguage?.name ?? '';
  },

  language: (item: Game, _: SortDirection) => {
    const { language } = item;

    return language?.name ?? '';
  },

  ratings: (item: Game, _: SortDirection) => {
    const { ratings } = item;

    return ratings.value ?? 0;
  },

  monitorNewItems: (item: Game, _: SortDirection) => {
    return item.monitorNewItems === 'all' ? 1 : 0;
  },
} as const;

const FILTER_PREDICATES = {
  episodeProgress: (item: Game, filterValue: number, type: FilterType) => {
    const { statistics } = item;
    const contentCount = statistics?.contentCount ?? 0;
    const contentFileCount = statistics?.contentFileCount ?? 0;

    const progress = contentCount
      ? (contentFileCount / contentCount) * 100
      : 100;

    const predicate = getFilterTypePredicate(type);
    return predicate(progress, filterValue);
  },

  missing: (item: Game, _filterValue: boolean, _: FilterType) => {
    const { statistics } = item;
    const contentCount = statistics?.contentCount ?? 0;
    const contentFileCount = statistics?.contentFileCount ?? 0;
    return contentCount - contentFileCount > 0;
  },

  nextAiring: (
    item: Game,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.nextAiring, filterValue, type);
  },

  previousAiring: (
    item: Game,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.previousAiring, filterValue, type);
  },

  added: (
    item: Game,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.added, filterValue, type);
  },

  ratings: (item: Game, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const value = item.ratings.value ?? 0;
    return predicate(value * 10, filterValue);
  },

  ratingVotes: (item: Game, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const votes = item.ratings.votes ?? 0;
    return predicate(votes, filterValue);
  },

  originalLanguage: (item: Game, filterValue: string, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const languageName = item.originalLanguage?.name ?? '';
    return predicate(languageName, filterValue);
  },

  releaseGroups: (item: Game, filterValue: string[], type: FilterType) => {
    const releaseGroups = item.statistics?.releaseGroups ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseGroups, filterValue);
  },

  releaseTypes: (item: Game, filterValue: string[], type: FilterType) => {
    const releaseTypes = item.statistics?.releaseTypes ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseTypes, filterValue);
  },

  episodeFileQualities: (
    item: Game,
    filterValue: number[],
    type: FilterType
  ) => {
    const contentFileQualities = (
      item.statistics?.contentFileQualities ?? []
    ).map((q) => q.id);
    const predicate = getFilterTypePredicate(type);
    return predicate(contentFileQualities, filterValue);
  },

  seasonCount: (item: Game, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const portCount = item.statistics?.portCount ?? 0;
    return predicate(portCount, filterValue);
  },

  sizeOnDisk: (item: Game, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const sizeOnDisk = item.statistics?.sizeOnDisk ?? 0;
    return predicate(sizeOnDisk, filterValue);
  },

  averageSizePerEpisode: (
    item: Game,
    filterValue: number,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const contentFileCount = item.statistics?.contentFileCount ?? 0;
    const averageSize =
      contentFileCount > 0
        ? (item.statistics?.sizeOnDisk ?? 0) / contentFileCount
        : 0;
    return predicate(averageSize, filterValue);
  },

  hasMissingSeason: (item: Game, filterValue: boolean, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const { ports = [] } = item;

    const hasMissingPort = ports.some((port) => {
      const statistics = port.statistics;
      const contentFileCount = statistics?.contentFileCount ?? 0;
      const contentCount = statistics?.contentCount ?? 0;
      const totalContentCount = statistics?.totalContentCount ?? 0;

      return (
        totalContentCount > 0 &&
        contentCount === totalContentCount &&
        contentFileCount === 0
      );
    });

    return predicate(hasMissingPort, filterValue);
  },

  seasonsMonitoredStatus: (
    item: Game,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { ports = [] } = item;

    const { monitoredCount, unmonitoredCount } = ports.reduce(
      (acc, { monitored }) => {
        if (monitored) {
          acc.monitoredCount++;
        } else {
          acc.unmonitoredCount++;
        }

        return acc;
      },
      { monitoredCount: 0, unmonitoredCount: 0 }
    );

    let portsMonitoredStatus = 'partial';

    if (monitoredCount === 0) {
      portsMonitoredStatus = 'none';
    } else if (unmonitoredCount === 0) {
      portsMonitoredStatus = 'all';
    }

    return predicate(portsMonitoredStatus, filterValue);
  },

  episodesMonitoredStatus: (
    item: Game,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { statistics = {} as Statistics } = item;
    const { monitoredContentCount = 0, totalContentCount = 0 } = statistics;

    let contentsMonitoredStatus = 'partial';

    if (monitoredContentCount === 0) {
      contentsMonitoredStatus = 'none';
    } else if (totalContentCount - monitoredContentCount === 0) {
      contentsMonitoredStatus = 'all';
    }

    return predicate(contentsMonitoredStatus, filterValue);
  },
} as const;

export const FILTER_BUILDER: FilterBuilderProp<Game>[] = [
  {
    name: 'monitored',
    label: () => translate('Monitored'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'status',
    label: () => translate('Status'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.SERIES_STATUS,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'network',
    label: () => translate('Network'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Game>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, game) => {
          if (game.network) {
            acc.push({
              id: game.network,
              name: game.network,
            });
          }

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'qualityProfileId',
    label: () => translate('QualityProfile'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.QUALITY_PROFILE,
  },
  {
    name: 'nextAiring',
    label: () => translate('NextAiring'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'previousAiring',
    label: () => translate('PreviousAiring'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'added',
    label: () => translate('Added'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'seasonCount',
    label: () => translate('SeasonCount'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'episodeProgress',
    label: () => translate('EpisodeProgress'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'path',
    label: () => translate('Path'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'rootFolderPath',
    label: () => translate('RootFolderPath'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'sizeOnDisk',
    label: () => translate('SizeOnDisk'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'averageSizePerEpisode',
    label: () => translate('AverageSizePerEpisode'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'genres',
    label: () => translate('Genres'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Game>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, game) => {
          game.genres.forEach((genre) => {
            acc.push({
              id: genre,
              name: genre,
            });
          });

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'originalLanguage',
    label: () => translate('OriginalLanguage'),
    type: filterBuilderTypes.EXACT,
    optionsSelector: function (items: ReadonlyArray<Game>) {
      const languageList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, game) => {
          if (game.originalLanguage) {
            acc.push({
              id: game.originalLanguage.name,
              name: game.originalLanguage.name,
            });
          }

          return acc;
        },
        []
      );

      return languageList.sort(sortByProp('name'));
    },
  },
  {
    name: 'releaseGroups',
    label: () => translate('ReleaseGroups'),
    type: filterBuilderTypes.ARRAY,
  },
  {
    name: 'releaseTypes',
    label: () => translate('ReleaseTypes'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.RELEASE_TYPES,
  },
  {
    name: 'episodeFileQualities',
    label: () => translate('ContentFileQualities'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.QUALITY,
  },
  {
    name: 'ratings',
    label: () => translate('Rating'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'ratingVotes',
    label: () => translate('RatingVotes'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'certification',
    label: () => translate('Certification'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'tags',
    label: () => translate('Tags'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.TAG,
  },
  {
    name: 'hasMissingSeason',
    label: () => translate('HasMissingSeason'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'seasonsMonitoredStatus',
    label: () => translate('SeasonsMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'episodesMonitoredStatus',
    label: () => translate('EpisodesMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'year',
    label: () => translate('Year'),
    type: filterBuilderTypes.NUMBER,
  },
];

const DEFAULT_GAMES: Game[] = [];

const useGames = () => {
  const { data, ...result } = useApiQuery<Game[]>({
    path: '/game',
    queryOptions: {
      staleTime: 5 * 60 * 1000,
      gcTime: Infinity,
    },
  });

  const gameMap = useMemo(() => {
    if (!data) {
      return new Map<number, Game>();
    }

    return new Map<number, Game>(data.map((game) => [game.id, game]));
  }, [data]);

  return {
    ...result,
    data: data ?? DEFAULT_GAMES,
    gameMap,
  };
};

export default useGames;

export const useGameIndex = () => {
  const { selectedFilterKey, sortKey, sortDirection } = useGameOptions();
  const { data: gamesData = [], ...queryResult } = useGames();
  const customFilters = useCustomFiltersList('series');

  const data = useMemo(() => {
    return clientSideFilterAndSort<
      Game,
      typeof FILTER_PREDICATES,
      typeof SORT_PREDICATES
    >(gamesData, {
      selectedFilterKey,
      filters: FILTERS,
      filterPredicates: FILTER_PREDICATES,
      customFilters,
      sortKey: sortKey as keyof Game,
      sortDirection,
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      sortPredicates: SORT_PREDICATES,
    });
  }, [customFilters, gamesData, selectedFilterKey, sortKey, sortDirection]);

  return {
    ...queryResult,
    data: data.data,
    totalItems: data.totalItems,
  };
};

export const useHasGames = () => {
  const { data: gamesData = [] } = useGames();

  return useMemo(() => {
    return gamesData.length > 0;
  }, [gamesData]);
};

export const useGame = (gameId?: number) => {
  const { gameMap } = useGames();

  return useMemo(() => {
    if (!gameId) {
      return undefined;
    }

    return gameMap.get(gameId);
  }, [gameMap, gameId]);
};

export const useMultipleGames = (gameIds: number[]) => {
  const { gameMap } = useGames();

  return useMemo(() => {
    if (gameIds.length === 0) {
      return DEFAULT_GAMES;
    }

    return gameIds.reduce((acc: Game[], gameId) => {
      const game = gameMap.get(gameId);

      if (game) {
        acc.push(game);
      }

      return acc;
    }, []);
  }, [gameMap, gameIds]);
};

interface SaveGamePayload extends Partial<Game> {
  id: number;
}

interface SaveGameRequest extends Omit<SaveGamePayload, 'ports'> {
  ports?: Omit<Port, 'statistics'>[];
}

interface DeleteGamePayload {
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface ToggleGameMonitoredPayload {
  monitored: boolean;
}

interface TogglePortMonitoredPayload {
  platformId: number;
  monitored: boolean;
}

interface UpdateGameMonitorPayload {
  games: {
    id: number;
    monitored?: boolean;
    ports?: {
      platformId: number;
      monitored: boolean;
    }[];
  }[];
  monitoringOptions?: {
    monitor: string;
  };
}

interface BulkDeleteGamesPayload {
  gameIds: number[];
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface SaveGameEditorPayload {
  gameIds: number[];
  monitored?: boolean;
  qualityProfileId?: number;
  seasonFolder?: boolean;
  rootFolderPath?: string;
  tags?: number[];
  applyTags?: string;
}

export const useSaveGame = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Game,
    SaveGameRequest,
    { data: SaveGameRequest; moveFiles: boolean }
  >({
    path: '/game',
    method: 'PUT',
    getRequest: ({ data, moveFiles }) => ({
      body: data,
      queryParams: { moveFiles },
    }),
    mutationOptions: {
      onSuccess: (updatedGame) => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          return oldGames.map((game) => {
            if (game.id === updatedGame.id) {
              return {
                ...game,
                ...updatedGame,
              };
            }

            return game;
          });
        });
      },
    },
  });

  const saveGame = useCallback(
    (
      { images, ports, statistics, translations, ...payload }: SaveGamePayload,
      moveFiles = false
    ) => {
      mutate({
        data: {
          ...payload,
          ports: ports?.map(({ statistics, ...port }) => port),
        },
        moveFiles,
      });
    },
    [mutate]
  );

  return {
    saveGame,
    isSaving: isPending,
    saveError: error,
  };
};

export const useDeleteGame = (gameId: number, options: DeleteGamePayload) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<unknown, void>({
    path: `/game/${gameId}`,
    queryParams: {
      ...options,
    },
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          return oldGames.filter((game) => game.id !== gameId);
        });
      },
    },
  });

  return {
    deleteGame: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export const useToggleGameMonitored = (gameId: number) => {
  const queryClient = useQueryClient();
  const game = useGame(gameId);

  const { mutate, isPending, error } = useApiMutation<
    Game,
    ToggleGameMonitoredPayload
  >({
    path: '/game',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedGame) => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          return oldGames.map((game) =>
            game.id === updatedGame.id ? updatedGame : game
          );
        });
      },
    },
  });
  const toggleGameMonitored = useCallback(
    (payload: ToggleGameMonitoredPayload) => {
      return mutate({ ...game, ...payload });
    },
    [game, mutate]
  );

  return {
    toggleGameMonitored,
    isTogglingGameMonitored: isPending,
    toggleGameMonitoredError: error,
  };
};

export const useTogglePortMonitored = (gameId: number) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Omit<Port, 'statistics'>,
    TogglePortMonitoredPayload
  >({
    path: `/game/${gameId}/port`,
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedPort) => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          return oldGames.map((game) => {
            if (game.id !== gameId) {
              return game;
            }

            return {
              ...game,
              ports: game.ports.map((port) =>
                port.platformId === updatedPort.platformId
                  ? { ...port, monitored: updatedPort.monitored }
                  : port
              ),
            };
          });
        });
      },
    },
  });

  return {
    togglePortMonitored: mutate,
    isTogglingPortMonitored: isPending,
    togglePortMonitoredError: error,
  };
};

export const useUpdateGameMonitor = (
  shouldFetchContentsAfterUpdate = false
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    UpdateGameMonitorPayload
  >({
    path: '/port/monitor',
    method: 'POST',
    mutationOptions: {
      onSuccess: (_, variables) => {
        if (shouldFetchContentsAfterUpdate) {
          variables.games.forEach((s) => {
            queryClient.invalidateQueries({
              queryKey: ['/content', { gameId: s.id }],
            });
          });
        }

        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          const updatedGamesById = new Map(
            variables.games.map((s) => [s.id, s])
          );

          return oldGames.map((game) => {
            const updatedGame = updatedGamesById.get(game.id);

            if (!updatedGame) {
              return game;
            }

            return {
              ...game,
              monitored: updatedGame.monitored ?? game.monitored,
              ports: game.ports.map((port) => {
                const updatedPort = updatedGame.ports?.find(
                  (s) => s.platformId === port.platformId
                );

                if (updatedPort) {
                  return {
                    ...port,
                    monitored: updatedPort.monitored,
                  };
                }

                return port;
              }),
            };
          });
        });
      },
    },
  });

  return {
    updateGameMonitor: mutate,
    isUpdatingGameMonitor: isPending,
    updateGameMonitorError: error,
  };
};

export const useSaveGameEditor = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Game[],
    SaveGameEditorPayload
  >({
    path: '/game/editor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedGames) => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          const updatedGamesById = new Map(
            updatedGames.map((updated) => [updated.id, updated])
          );

          return oldGames.map((game) => {
            const updatedGameData = updatedGamesById.get(game.id);

            if (updatedGameData) {
              const { images, rootFolderPath, statistics, ...propsToUpdate } =
                updatedGameData;

              return { ...game, ...propsToUpdate };
            }

            return game;
          });
        });
      },
    },
  });

  return {
    saveGameEditor: mutate,
    isSavingGameEditor: isPending,
    saveGameEditorError: error,
  };
};

export const useBulkDeleteGames = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    BulkDeleteGamesPayload
  >({
    path: '/game/editor',
    method: 'DELETE',
    mutationOptions: {
      onSuccess: (_, variables) => {
        const gameIds = new Set(variables.gameIds);

        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return oldGames;
          }

          return oldGames.filter((game) => !gameIds.has(game.id));
        });
      },
    },
  });

  return {
    bulkDeleteGames: mutate,
    isBulkDeleting: isPending,
    bulkDeleteError: error,
  };
};
