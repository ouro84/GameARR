import React, { useCallback, useMemo } from 'react';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import FilterMenu from 'Components/Menu/FilterMenu';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import { align, kinds } from 'Helpers/Props';
import formatBytes from 'Utilities/Number/formatBytes';
import roundNumber from 'Utilities/Number/roundNumber';
import translate from 'Utilities/String/translate';
import BarChart, { BarChartItem } from './Charts/BarChart';
import DoughnutChart, { DoughnutChartItem } from './Charts/DoughnutChart';
import StatisticsFilterModal from './StatisticsFilterModal';
import {
  setStatisticsOption,
  useStatisticsOption,
} from './statisticsOptionsStore';
import StatisticsSummary, { SummaryItem } from './StatisticsSummary';
import useChartColors from './useChartColors';
import useStatistics, { FILTERS } from './useStatistics';
import styles from './Statistics.module.css';

function Statistics() {
  const selectedFilterKey = useStatisticsOption('selectedFilterKey');
  const customFilters = useCustomFiltersList('statistics');
  const colors = useChartColors();

  const { data, isLoading, error } = useStatistics();

  const handleFilterSelect = useCallback((key: string | number) => {
    setStatisticsOption('selectedFilterKey', key);
  }, []);

  const summaryItems = useMemo<SummaryItem[]>(() => {
    if (!data) {
      return [];
    }

    const downloadedPercent = data.totalContentCount
      ? roundNumber(
          (data.downloadedContentCount / data.totalContentCount) * 100
        )
      : 0;

    const wantedContentCount =
      data.downloadedContentCount + data.missingContentCount;
    const completedPercent = wantedContentCount
      ? roundNumber((data.downloadedContentCount / wantedContentCount) * 100)
      : 0;

    const averageSizePerContent = data.contentFileCount
      ? data.sizeOnDisk / data.contentFileCount
      : 0;

    return [
      {
        label: translate('Games'),
        value: data.gameCount.toLocaleString(),
        secondary: `${data.monitoredGameCount.toLocaleString()} ${translate(
          'Monitored'
        )} · ${data.completedGameCount.toLocaleString()} ${translate(
          'Completed'
        )}`,
      },
      {
        label: translate('Ports'),
        value: data.portCount.toLocaleString(),
        secondary: `${data.completedPortCount.toLocaleString()} ${translate(
          'Completed'
        )}`,
      },
      {
        label: translate('TotalEpisodes'),
        value: data.totalContentCount.toLocaleString(),
        secondary: `${data.monitoredContentCount.toLocaleString()} ${translate(
          'Monitored'
        )}`,
      },
      {
        label: translate('ContentFiles'),
        value: data.contentFileCount.toLocaleString(),
        secondary: `${downloadedPercent}% ${translate('Downloaded')}`,
      },
      {
        label: translate('MissingContents'),
        value: data.missingContentCount.toLocaleString(),
        secondary: `${completedPercent}% ${translate('Completed')}`,
      },
      {
        label: translate('SizeOnDisk'),
        value: formatBytes(data.sizeOnDisk),
        secondary: `${formatBytes(averageSizePerContent)} ${translate(
          'AverageSizePerContent'
        )}`,
      },
    ];
  }, [data]);

  const statusItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return [
      {
        label: translate('Released'),
        value: data.releasedGameCount,
        color: colors.successColor,
      },
      {
        label: translate('Cancelled'),
        value: data.cancelledGameCount,
        color: colors.bar,
      },
      {
        label: translate('Upcoming'),
        value: data.upcomingGameCount,
        color: colors.warningColor,
      },
      {
        label: translate('Deleted'),
        value: data.deletedGameCount,
        color: colors.dangerColor,
      },
    ];
  }, [colors, data]);

  const episodeItems = useMemo<DoughnutChartItem[]>(() => {
    if (!data) {
      return [];
    }

    const otherCount = Math.max(
      0,
      data.totalContentCount -
        data.downloadedContentCount -
        data.missingContentCount -
        data.unreleasedContentCount
    );

    return [
      {
        label: translate('Downloaded'),
        value: data.downloadedContentCount,
        color: colors.successColor,
      },
      {
        label: translate('Missing'),
        value: data.missingContentCount,
        color: colors.dangerColor,
      },
      {
        label: translate('Unreleased'),
        value: data.unreleasedContentCount,
        color: colors.palette[6],
      },
      {
        label: translate('Unmonitored'),
        value: otherCount,
        color: colors.grayColor,
      },
    ];
  }, [colors, data]);

  const qualityProfileItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityProfileStatistics.map((profile) => {
      return {
        label: profile.name,
        value: profile.gameCount,
        tooltipLines: [
          `${translate(
            'ContentFiles'
          )}: ${profile.contentFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(profile.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const qualityItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.qualityStatistics.map((quality) => {
      return {
        label: quality.quality.name,
        value: quality.contentFileCount,
        tooltipLines: [
          `${translate('SizeOnDisk')}: ${formatBytes(quality.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  const tagItems = useMemo<BarChartItem[]>(() => {
    if (!data) {
      return [];
    }

    return data.tagStatistics.map((tag) => {
      return {
        label: tag.label,
        value: tag.gameCount,
        tooltipLines: [
          `${translate(
            'ContentFiles'
          )}: ${tag.contentFileCount.toLocaleString()}`,
          `${translate('SizeOnDisk')}: ${formatBytes(tag.sizeOnDisk)}`,
        ],
      };
    });
  }, [data]);

  return (
    <PageContent title={translate('Statistics')}>
      <PageToolbar>
        <PageToolbarSpacer />

        <ToolbarItem id="filter" pinned={true}>
          <FilterMenu
            alignMenu={align.RIGHT}
            selectedFilterKey={selectedFilterKey}
            filters={FILTERS}
            customFilters={customFilters}
            filterModalConnectorComponent={StatisticsFilterModal}
            onFilterSelect={handleFilterSelect}
          />
        </ToolbarItem>
      </PageToolbar>

      <PageContentBody>
        <PageHeading
          scope={translate('Media')}
          title={translate('Statistics')}
        />

        {isLoading ? <LoadingIndicator /> : null}

        {!isLoading && error ? (
          <Alert kind={kinds.DANGER}>{translate('StatisticsLoadError')}</Alert>
        ) : null}

        {!isLoading && !error && data ? (
          <div className={styles.chartsContainer}>
            <StatisticsSummary items={summaryItems} />

            <div className={styles.charts}>
              <DoughnutChart
                title={translate('SeriesByStatus')}
                items={statusItems}
              />

              <DoughnutChart
                title={translate('Contents')}
                items={episodeItems}
              />
            </div>

            <div className={styles.charts}>
              <BarChart
                title={translate('QualityProfiles')}
                items={qualityProfileItems}
              />

              <BarChart
                title={translate('EpisodeQualities')}
                items={qualityItems}
              />

              {tagItems.length ? (
                <BarChart title={translate('SeriesTags')} items={tagItems} />
              ) : null}
            </div>
          </div>
        ) : null}
      </PageContentBody>
    </PageContent>
  );
}

export default Statistics;
