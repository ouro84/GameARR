import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';

interface GamePortOptions {
  sortKey: string;
  sortDirection: SortDirection;
}

const { useOptions, setSort } = createOptionsStore<GamePortOptions>(
  'game_port_options',
  () => {
    return {
      sortKey: 'releaseDate',
      sortDirection: 'ascending',
    };
  }
);

export const useGamePortOptions = useOptions;
export const setGamePortSort = setSort;
