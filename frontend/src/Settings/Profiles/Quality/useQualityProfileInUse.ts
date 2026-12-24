import { useMemo } from 'react';
import useGames from 'Game/useGames';
import { useImportListsData } from 'Settings/ImportLists/ImportLists/useImportLists';

function useQualityProfileInUse(id: number | undefined) {
  const { data: series = [] } = useGames();
  const importLists = useImportListsData();

  return useMemo(() => {
    if (!id) {
      return {
        seriesCount: 0,
        importsCount: 0,
      };
    }

    return {
      seriesCount: series.filter((s) => s.qualityProfileId === id).length,
      importListCount: importLists.filter(
        (list) => list.qualityProfileId === id
      ).length,
    };
  }, [id, series, importLists]);
}

export default useQualityProfileInUse;
