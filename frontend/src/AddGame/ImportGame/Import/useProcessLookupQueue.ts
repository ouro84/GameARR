import { useEffect } from 'react';
import { useLookupGames } from 'AddGame/AddNewGame/useAddGame';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import getProposedGame from './getProposedGame';
import {
  completeLookup,
  stopProcessing,
  useCurrentLookupItem,
} from './importGameStore';

// Searches for the queued items one after the other, whether their card is displayed or not.
// An error stops the queue: with missing IGDB keys, every other search would fail as well.
const useProcessLookupQueue = (platformId: number) => {
  const item = useCurrentLookupItem();
  const title = item?.element.title ?? '';
  const needsLookup = !!item && !item.hasSearched && !!title;

  const { isFetching, isFetched, error, data } = useLookupGames(
    title,
    needsLookup
  );

  useEffect(() => {
    // The user is choosing the Game
    if (!item || item.isEditing) {
      return;
    }

    if (!needsLookup) {
      completeLookup(item.id, item.selectedGame);
      return;
    }

    if (isFetching || !isFetched) {
      return;
    }

    if (error) {
      stopProcessing(getErrorMessage(error) || error.message);
      return;
    }

    completeLookup(item.id, getProposedGame(data, item.element, platformId));
  }, [item, needsLookup, isFetching, isFetched, error, data, platformId]);
};

export default useProcessLookupQueue;
