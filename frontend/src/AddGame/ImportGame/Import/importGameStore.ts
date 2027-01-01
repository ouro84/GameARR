import { create } from 'zustand';
import { useShallow } from 'zustand/react/shallow';
import Game from 'Game/Game';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { LibraryElement } from '../useLibraryFolder';

interface ImportGameViewOptions {
  compactRows: boolean;
}

const viewOptions = createOptionsStore<ImportGameViewOptions>(
  'import_game_view_options',
  () => {
    return {
      compactRows: false,
    };
  }
);

export const useImportGameViewOption = viewOptions.useOption;
export const setImportGameViewOption = viewOptions.setOption;

export interface ImportGameItem {
  // The name of the element
  id: string;
  element: LibraryElement;
  selectedGame?: Game;
  hasSearched: boolean;
  isEditing: boolean;
}

// What became of an element, with the Game that was chosen for it
export interface ImportGameResult {
  igdbId: number;
  isImported: boolean;
  reason?: string;
}

interface ImportGameState {
  items: Record<string, ImportGameItem>;
  results: Record<string, ImportGameResult>;
  lookupQueue: string[];
  lookupError?: string;
}

const defaultState: ImportGameState = {
  items: {},
  results: {},
  lookupQueue: [],
  lookupError: undefined,
};

const importGameStore = create<ImportGameState>()(() => defaultState);

// A Game that the library already has is proposed without searching for it
export const setImportGameElements = (
  elements: LibraryElement[],
  games: readonly Game[]
) => {
  importGameStore.setState((state) => {
    const items = elements.reduce<Record<string, ImportGameItem>>(
      (acc, element) => {
        const id = element.name;
        const item = state.items[id];

        if (item?.element === element) {
          acc[id] = item;

          return acc;
        }

        const selectedGame =
          item?.selectedGame ??
          (element.gameId == null
            ? undefined
            : games.find((game) => game.id === element.gameId));

        acc[id] = {
          id,
          element,
          selectedGame,
          hasSearched: !!item?.hasSearched || !!selectedGame,
          isEditing: !!item?.isEditing,
        };

        return acc;
      },
      {}
    );

    return {
      items,
      lookupQueue: state.lookupQueue.filter((id) => id in items),
    };
  });
};

export const updateImportGameItem = (
  itemData: Partial<ImportGameItem> & Pick<ImportGameItem, 'id'>
) => {
  importGameStore.setState((state) => {
    const existingItem = state.items[itemData.id];

    if (existingItem) {
      return {
        items: {
          ...state.items,
          [itemData.id]: {
            ...existingItem,
            ...itemData,
          },
        },
      };
    }

    return state;
  });
};

// An undefined result forgets the previous one
export const setImportGameResults = (
  results: Record<string, ImportGameResult | undefined>
) => {
  importGameStore.setState((state) => ({
    results: Object.fromEntries(
      Object.entries({ ...state.results, ...results }).filter(
        (entry): entry is [string, ImportGameResult] => entry[1] != null
      )
    ),
  }));
};

export const clearImportGames = () => {
  importGameStore.setState(defaultState);
};

export const startProcessing = () => {
  importGameStore.setState((state) => ({
    lookupQueue: Object.values(state.items)
      .filter((item) => !item.hasSearched)
      .map((item) => item.id),
    lookupError: undefined,
  }));
};

export const stopProcessing = (lookupError?: string) => {
  importGameStore.setState({ lookupQueue: [], lookupError });
};

export const completeLookup = (id: string, selectedGame?: Game) => {
  updateImportGameItem({ id, hasSearched: true, selectedGame });

  importGameStore.setState((state) => ({
    lookupQueue: state.lookupQueue.filter((queuedId) => queuedId !== id),
  }));
};

// The queue is processed one item at a time
export const useCurrentLookupItem = (): ImportGameItem | undefined => {
  return importGameStore((state) => state.items[state.lookupQueue[0]]);
};

export const useLookupQueueHasItems = () => {
  return importGameStore((state) => state.lookupQueue.length > 0);
};

export const useLookupError = () => {
  return importGameStore((state) => state.lookupError);
};

// In the order of the ids
export const useImportGameItems = (ids: string[]) => {
  return importGameStore(
    useShallow((state) => ids.flatMap((id) => state.items[id] ?? []))
  );
};

export const useImportGameResults = () => {
  return importGameStore((state) => state.results);
};

export const getImportGameItems = (ids: string[]) => {
  const { items } = importGameStore.getState();

  return ids.flatMap((id) => items[id] ?? []);
};
