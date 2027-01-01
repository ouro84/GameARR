import Game from 'Game/Game';
import type { ImportGameItem, ImportGameResult } from './importGameStore';

type ImportGameEligibilityItem = Pick<
  ImportGameItem,
  'id' | 'element' | 'selectedGame'
>;

export type ImportGameEligibility =
  | 'ready'
  | 'unmatched'
  | 'existing'
  | 'duplicate'
  | 'importing'
  | 'imported';

interface ImportGameEligibilityOptions {
  items: ImportGameEligibilityItem[];
  platformId: number;
  games: readonly Game[];
  importingIds: Set<string>;
  results: Record<string, ImportGameResult>;
}

export interface ImportGameEligibilityResult {
  eligibilityById: Map<string, ImportGameEligibility>;
  duplicateIdsByIgdbId: Map<number, string[]>;
}

export interface ImportGameSelectionResult {
  importableIds: string[];
  duplicateIdsToDeselect: Set<string>;
}

export function getImportGameSelection(
  { eligibilityById, duplicateIdsByIgdbId }: ImportGameEligibilityResult,
  selectedIds: string[]
): ImportGameSelectionResult {
  const selectedIdSet = new Set(selectedIds);
  const chosenDuplicateIds = new Set<string>();
  const duplicateIdsToDeselect = new Set<string>();

  duplicateIdsByIgdbId.forEach((duplicateIds) => {
    let hasChosenId = false;

    duplicateIds.forEach((duplicateId) => {
      if (!selectedIdSet.has(duplicateId)) {
        return;
      }

      if (hasChosenId) {
        duplicateIdsToDeselect.add(duplicateId);
      } else {
        chosenDuplicateIds.add(duplicateId);
        hasChosenId = true;
      }
    });
  });

  const importableIds = selectedIds.filter((id) => {
    const status = eligibilityById.get(id);

    return status === 'ready' || chosenDuplicateIds.has(id);
  });

  return { importableIds, duplicateIdsToDeselect };
}

// The reason belongs to the Game that was refused: it goes away when the user chooses another one
export function getFailureReason(
  { selectedGame }: Pick<ImportGameItem, 'selectedGame'>,
  result: ImportGameResult | undefined
) {
  if (
    !result ||
    result.isImported ||
    (selectedGame && selectedGame.igdbId !== result.igdbId)
  ) {
    return undefined;
  }

  return result.reason;
}

// The list of elements says it for the Game that it proposes. For any other one, the count includes the DLC.
function hasFileOnPlatform(
  game: Game | undefined,
  { element }: ImportGameEligibilityItem,
  platformId: number
) {
  if (!game) {
    return false;
  }

  if (game.id === element.gameId) {
    return element.hasFile;
  }

  const port = game.ports.find((p) => p.platformId === platformId);

  return (port?.statistics?.contentFileCount ?? 0) > 0;
}

export function getImportGameEligibility({
  items,
  platformId,
  games,
  importingIds,
  results,
}: ImportGameEligibilityOptions): ImportGameEligibilityResult {
  const gamesByIgdbId = new Map(games.map((game) => [game.igdbId, game]));
  const importedIgdbIds = new Set<number>();
  const eligibilityById = new Map<string, ImportGameEligibility>();
  const idsByIgdbId = new Map<number, string[]>();

  Object.values(results).forEach(({ igdbId, isImported }) => {
    if (isImported) {
      importedIgdbIds.add(igdbId);
    }
  });

  items.forEach((item) => {
    const { id, selectedGame } = item;

    if (results[id]?.isImported) {
      eligibilityById.set(id, 'imported');
    } else if (importingIds.has(id)) {
      eligibilityById.set(id, 'importing');
    } else if (!selectedGame) {
      eligibilityById.set(id, 'unmatched');
    } else if (
      importedIgdbIds.has(selectedGame.igdbId) ||
      hasFileOnPlatform(
        gamesByIgdbId.get(selectedGame.igdbId),
        item,
        platformId
      )
    ) {
      eligibilityById.set(id, 'existing');
    } else {
      eligibilityById.set(id, 'ready');
      idsByIgdbId.set(selectedGame.igdbId, [
        ...(idsByIgdbId.get(selectedGame.igdbId) ?? []),
        id,
      ]);
    }
  });

  const duplicateIdsByIgdbId = new Map<number, string[]>();

  idsByIgdbId.forEach((ids, igdbId) => {
    if (ids.length > 1) {
      duplicateIdsByIgdbId.set(igdbId, ids);
      ids.forEach((id) => eligibilityById.set(id, 'duplicate'));
    }
  });

  return {
    eligibilityById,
    duplicateIdsByIgdbId,
  };
}
