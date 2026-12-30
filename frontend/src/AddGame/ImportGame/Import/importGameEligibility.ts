import type { ImportGameItem } from './importGameStore';

type ImportGameEligibilityItem = Pick<ImportGameItem, 'id' | 'selectedGame'>;

export type ImportGameEligibility =
  | 'ready'
  | 'unmatched'
  | 'existing'
  | 'duplicate';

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

export function getImportGameEligibility(
  items: ImportGameEligibilityItem[],
  existingIgdbIds: Set<number>
): ImportGameEligibilityResult {
  const idsByIgdbId = items.reduce<Map<number, string[]>>((ids, item) => {
    const igdbId = item.selectedGame?.igdbId;

    if (igdbId != null) {
      const existingIds = ids.get(igdbId);

      if (existingIds) {
        existingIds.push(item.id);
      } else {
        ids.set(igdbId, [item.id]);
      }
    }

    return ids;
  }, new Map());

  const eligibilityById = items.reduce<Map<string, ImportGameEligibility>>(
    (eligibility, item) => {
      const igdbId = item.selectedGame?.igdbId;
      let status: ImportGameEligibility = 'unmatched';

      if (igdbId != null && existingIgdbIds.has(igdbId)) {
        status = 'existing';
      } else if (igdbId != null && (idsByIgdbId.get(igdbId)?.length ?? 0) > 1) {
        status = 'duplicate';
      } else if (igdbId != null) {
        status = 'ready';
      }

      eligibility.set(item.id, status);

      return eligibility;
    },
    new Map()
  );

  const duplicateIdsByIgdbId = new Map<number, string[]>();

  idsByIgdbId.forEach((ids, igdbId) => {
    if (ids.length > 1 && !existingIgdbIds.has(igdbId)) {
      duplicateIdsByIgdbId.set(igdbId, ids);
    }
  });

  return {
    eligibilityById,
    duplicateIdsByIgdbId,
  };
}
