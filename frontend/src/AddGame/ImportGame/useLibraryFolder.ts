import useApiQuery from 'Helpers/Hooks/useApiQuery';

// A file or a folder that no Game of the library has. The title and the year are read in its name.
export interface LibraryElement {
  name: string;
  isFolder: boolean;
  // Unknown for a folder: the server would take seconds to read it
  size?: number | null;
  title: string;
  year?: number | null;
  // The Game of the library that the name designates, and whether it already has a file on this platform
  gameId?: number | null;
  hasFile: boolean;
}

interface LibraryFolder {
  platformId: number;
  unusableReason?: string | null;
  elements: LibraryElement[];
}

const DEFAULT_ELEMENTS: LibraryElement[] = [];

const useLibraryFolder = (platformId: number) => {
  const { data, error, isFetchedAfterMount, refetch } =
    useApiQuery<LibraryFolder>({
      path: '/libraryimport',
      queryParams: { platformId },
      queryOptions: {
        // The screen keeps what became of each element until it is opened again
        refetchOnReconnect: false,
        refetchOnWindowFocus: false,
      },
    });

  return {
    elements: data?.elements ?? DEFAULT_ELEMENTS,
    unusableReason: data?.unusableReason,
    error,
    // What an earlier visit read may have been imported since
    isFetched: isFetchedAfterMount,
    refetch,
  };
};

export default useLibraryFolder;
