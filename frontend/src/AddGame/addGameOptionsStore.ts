import { GameMonitor } from 'Game/Game';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import Language from 'Language/Language';
import { usePreferredMetadataLanguage } from 'Language/useLanguages';

export interface AddGameOptions {
  rootFolderPath: string;
  language: Language | null;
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
      language: null,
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

export const useAddGameLanguage = () => {
  const language = useAddGameOption('language');
  const preferredLanguage = usePreferredMetadataLanguage();

  return language ?? preferredLanguage;
};
