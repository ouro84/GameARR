import { useQueryClient } from '@tanstack/react-query';
import AddGame from 'AddGame/AddGame';
import { AddGameOptions } from 'AddGame/addGameOptionsStore';
import Game from 'Game/Game';
import useApiMutation, {
  addOrUpdateQueryClientItem,
} from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Language from 'Language/Language';

interface AddGamePayload
  extends AddGame,
    Omit<
      AddGameOptions,
      'monitor' | 'searchForMissingContents' | 'searchForCutoffUnmetContents'
    > {
  language: Language;
}

const DEFAULT_GAMES: AddGame[] = [];

export const useLookupGames = (query: string, isEnabled = true) => {
  const result = useApiQuery<AddGame[]>({
    path: '/game/lookup',
    queryParams: {
      term: query,
    },
    queryOptions: {
      enabled: isEnabled && !!query,
      // Disable refetch on window focus to prevent refetching when the user switch tabs
      refetchOnWindowFocus: false,
      // Show at once why IGDB cannot answer (missing or refused keys)
      retry: false,
    },
  });

  return {
    ...result,
    data: result.data ?? DEFAULT_GAMES,
  };
};

export const useAddGame = () => {
  const queryClient = useQueryClient();

  const { isPending, error, mutate } = useApiMutation<Game, AddGamePayload>({
    path: '/game',
    method: 'POST',
    mutationOptions: {
      onSuccess: (newGame) => {
        queryClient.setQueryData<Game[]>(['/game'], (oldGames = []) =>
          addOrUpdateQueryClientItem(oldGames, newGame, 'id')
        );
      },
    },
  });

  return {
    isAdding: isPending,
    addError: error,
    addGame: mutate,
  };
};
