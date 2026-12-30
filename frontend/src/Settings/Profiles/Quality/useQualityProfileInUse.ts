import { useMemo } from 'react';
import useGames from 'Game/useGames';
import { useImportListsData } from 'Settings/ImportLists/ImportLists/useImportLists';

function useQualityProfileInUse(id: number | undefined) {
  const { data: games = [] } = useGames();
  const importLists = useImportListsData();

  return useMemo(() => {
    if (!id) {
      return {
        gameCount: 0,
        importListCount: 0,
      };
    }

    return {
      gameCount: games.filter((g) => g.qualityProfileId === id).length,
      importListCount: importLists.filter(
        (list) => list.qualityProfileId === id
      ).length,
    };
  }, [id, games, importLists]);
}

export default useQualityProfileInUse;
