import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useMemo, useRef } from 'react';
import Command, {
  LibraryImportCommandBody,
  NewCommandBody,
} from 'Commands/Command';
import CommandNames from 'Commands/CommandNames';
import useCommands from 'Commands/useCommands';
import useApiMutation, {
  addOrUpdateQueryClientItem,
} from 'Helpers/Hooks/useApiMutation';
import { isCommandExecuting } from 'Utilities/Command';
import translate from 'Utilities/String/translate';
import {
  getImportGameItems,
  ImportGameResult,
  setImportGameResults,
} from './importGameStore';

function getElements(command: Command | undefined, platformId: number) {
  if (command?.name !== CommandNames.LibraryImport) {
    return [];
  }

  return (command.body as LibraryImportCommandBody).elements.filter(
    (element) => element.platformId === platformId
  );
}

// The result of each element is in the body of the command, which the server forgets some minutes after its end.
// An import that runs when the screen opens is followed like one that starts from it.
const useLibraryImport = (platformId: number, onResultLost: () => void) => {
  const queryClient = useQueryClient();
  const { data: commands } = useCommands();

  const command = useMemo(
    () =>
      commands.reduce<Command | undefined>(
        (latest, current) =>
          getElements(current, platformId).length > 0 &&
          (!latest || current.id > latest.id)
            ? current
            : latest,
        undefined
      ),
    [commands, platformId]
  );

  const isExecuting = isCommandExecuting(command);

  // The elements are read after the end of this import: one of them cannot be imported already
  const endedCommandId = useRef(isExecuting ? undefined : command?.id);

  const followedCommandId = useRef<number>();

  const {
    isPending,
    error: importError,
    mutate,
  } = useApiMutation<Command, NewCommandBody>({
    method: 'POST',
    path: '/command',
    mutationOptions: {
      onSuccess: (newCommand) => {
        followedCommandId.current = newCommand.id;

        queryClient.setQueryData<Command[]>(['/command'], (oldCommands = []) =>
          addOrUpdateQueryClientItem(oldCommands, newCommand, 'id')
        );
      },
    },
  });

  const importingIds = useMemo(
    () =>
      new Set(
        isExecuting
          ? getElements(command, platformId)
              .filter(({ result }) => result === 'pending')
              .map(({ name }) => name)
          : []
      ),
    [command, isExecuting, platformId]
  );

  useEffect(() => {
    const results: Record<string, ImportGameResult | undefined> = {};

    getElements(command, platformId).forEach(
      ({ name, igdbId, result, reason }) => {
        if (result === 'pending' && isExecuting) {
          results[name] = undefined;
        } else if (result !== 'imported') {
          results[name] = {
            igdbId,
            isImported: false,
            reason: reason || translate('LibraryImportInterrupted'),
          };
        } else if (command?.id !== endedCommandId.current) {
          results[name] = { igdbId, isImported: true };
        }
      }
    );

    setImportGameResults(results);
  }, [command, isExecuting, platformId]);

  useEffect(() => {
    if (isExecuting) {
      followedCommandId.current = command?.id;
      return;
    }

    if (followedCommandId.current == null) {
      return;
    }

    // Cancelled, or ended while the connection to the server was lost
    if (command?.id !== followedCommandId.current) {
      onResultLost();
    }

    followedCommandId.current = undefined;

    // A Game can be added although its element was refused
    queryClient.invalidateQueries({ queryKey: ['/game'] });
  }, [command, isExecuting, onResultLost, queryClient]);

  const importGames = useCallback(
    (ids: string[]) => {
      const elements = getImportGameItems(ids).flatMap(({ id, selectedGame }) =>
        selectedGame
          ? [{ platformId, name: id, igdbId: selectedGame.igdbId }]
          : []
      );

      if (elements.length > 0) {
        mutate({ name: CommandNames.LibraryImport, elements });
      }
    },
    [platformId, mutate]
  );

  return {
    importGames,
    importingIds,
    isImporting: isPending || isExecuting,
    importError,
  };
};

export default useLibraryImport;
