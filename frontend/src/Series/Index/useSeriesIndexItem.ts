import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting } from 'Commands/useCommands';
import { useSingleSeries } from 'Series/useSeries';
import useSeriesQualityProfile from 'Series/useSeriesQualityProfile';

export function useSeriesIndexItem(seriesId: number) {
  const series = useSingleSeries(seriesId);
  const qualityProfile = useSeriesQualityProfile(series);

  const isRefreshingSeries = useCommandExecuting(CommandNames.RefreshSeries, {
    gameIds: [seriesId],
  });

  const isSearchingSeries = useCommandExecuting(CommandNames.GameSearch, {
    gameId: seriesId,
  });

  return {
    series,
    qualityProfile,
    isRefreshingSeries,
    isSearchingSeries,
  };
}

export default useSeriesIndexItem;
