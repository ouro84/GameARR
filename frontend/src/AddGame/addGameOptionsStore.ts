import { GameMonitor } from 'Game/Game';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';

export interface AddGameOptions {
  rootFolderPath: string;
  monitor: GameMonitor;
  qualityProfileId: number;
  seasonFolder: boolean;
  searchForMissingContents: boolean;
  searchForCutoffUnmetContents: boolean;
  tags: number[];
}

const { useOptions, useOption, setOption } = createOptionsStore<AddGameOptions>(
  'add_game_options',
  () => {
    return {
      rootFolderPath: '',
      monitor: 'all',
      qualityProfileId: 0,
      seasonFolder: true,
      searchForMissingContents: false,
      searchForCutoffUnmetContents: false,
      tags: [],
    };
  }
);

export const useAddGameOptions = useOptions;
export const useAddGameOption = useOption;
export const setAddGameOption = setOption;
