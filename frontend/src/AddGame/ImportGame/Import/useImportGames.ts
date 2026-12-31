import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import Game from 'Game/Game';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { getImportGameItems, removeImportGameItems } from './importGameStore';

export const useImportGames = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Game[], Game[]>({
    path: '/game/import',
    method: 'POST',
    mutationOptions: {
      onSuccess: (data) => {
        queryClient.invalidateQueries({ queryKey: ['/rootFolder'] });
        queryClient.setQueryData<Game[]>(['/game'], (oldGames) => {
          if (!oldGames) {
            return data;
          }

          return [...oldGames, ...data];
        });
      },
    },
  });

  const importGames = useCallback(
    (ids: string[]) => {
      const items = getImportGameItems(ids);
      const addedIds: string[] = [];

      const allNewGames = ids.reduce<Game[]>((acc, id) => {
        const item = items.find((i) => i.id === id);
        const selectedGame = item?.selectedGame;

        // Make sure we have a selected game and the same game hasn't been added yet.
        if (
          selectedGame &&
          !acc.some((a) => a.igdbId === selectedGame.igdbId)
        ) {
          const newGame: Game = {
            ...selectedGame,
            monitored: true,
            monitorNewItems: 'all',
            addOptions: {
              monitor: item.monitor,
              searchForMissingContents: false,
              searchForCutoffUnmetContents: false,
            },
            tags: [],
          };

          addedIds.push(id);
          acc.push(newGame);
        }

        return acc;
      }, []);

      if (allNewGames.length > 0) {
        mutate(allNewGames, {
          onSuccess: () => removeImportGameItems(addedIds),
        });
      }
    },
    [mutate]
  );

  return {
    isImporting: isPending,
    importError: error,
    importGames,
  };
};
