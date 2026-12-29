import {
  createOptionsStore,
  PageableOptions,
} from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';
import ImportMode from './ImportMode';

export interface InteractiveImportOptions
  extends Pick<PageableOptions, 'sortKey' | 'sortDirection'> {
  importMode: ImportMode;
}

function createInteractiveImportOptionsStore(
  name: string,
  sortDirection: SortDirection
) {
  return createOptionsStore<InteractiveImportOptions>(name, () => {
    return {
      sortKey: 'relativePath',
      sortDirection,
      importMode: 'chooseImportMode',
    };
  });
}

export type InteractiveImportOptionsStore = ReturnType<
  typeof createInteractiveImportOptionsStore
>;

export const interactiveImportOptionsStore =
  createInteractiveImportOptionsStore(
    'interactive_import_options',
    'ascending'
  );

export const manageContentsOptionsStore = createInteractiveImportOptionsStore(
  'manage_contents_options',
  'descending'
);
