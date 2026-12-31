import React from 'react';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import LegendItem from './LegendItem';
import styles from './Legend.module.css';

function Legend() {
  const { showCutoffUnmetIcon, fullColorEvents } = useCalendarOptions();

  return (
    <div className={styles.legend}>
      <div>
        <LegendItem
          status="unreleased"
          name={translate('Unreleased')}
          tooltip={translate('CalendarLegendContentUnreleasedTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="unmonitored"
          name={translate('Unmonitored')}
          tooltip={translate('CalendarLegendContentUnmonitoredTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="missing"
          name={translate('Missing')}
          tooltip={translate('CalendarLegendContentMissingTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      <div>
        <LegendItem
          status="downloading"
          name={translate('Downloading')}
          tooltip={translate('CalendarLegendContentDownloadingTooltip')}
          fullColorEvents={fullColorEvents}
        />

        <LegendItem
          status="downloaded"
          name={translate('Downloaded')}
          tooltip={translate('CalendarLegendContentDownloadedTooltip')}
          fullColorEvents={fullColorEvents}
        />
      </div>

      {showCutoffUnmetIcon ? (
        <div>
          <LegendItem
            name={translate('CutoffNotMet')}
            icon={icons.CUTOFF_NOT_MET}
            kind={kinds.WARNING}
            fullColorEvents={fullColorEvents}
            tooltip={translate('PreferenceCutoffNotMet')}
          />
        </div>
      ) : null}
    </div>
  );
}

export default Legend;
