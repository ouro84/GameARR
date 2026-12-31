import { GameMonitor } from 'Game/Game';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';

export interface AddGameOptions {
  monitor: GameMonitor;
  searchForMissingContents: boolean;
  searchForCutoffUnmetContents: boolean;
  tags: number[];
}

const { useOptions, setOption } = createOptionsStore<AddGameOptions>(
  'add_game_options',
  () => {
    return {
      monitor: 'all',
      searchForMissingContents: false,
      searchForCutoffUnmetContents: false,
      tags: [],
    };
  }
);

export const useAddGameOptions = useOptions;
export const setAddGameOption = setOption;
