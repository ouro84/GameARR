import moment from 'moment-timezone';
import React, { useCallback } from 'react';
import { useQueueDetails } from 'Activity/Queue/Details/QueueDetailsProvider';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import { icons } from 'Helpers/Props';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import useCalendar, {
  setCalendarSearchMissingContentIds,
  useCalendarRange,
  useCalendarSearchMissingContentIds,
} from './useCalendar';

const useMissingContentIdsSelector = () => {
  const { start, end } = useCalendarRange();
  const { data } = useCalendar();
  const queueDetails = useQueueDetails();

  return data.reduce<number[]>((acc, content) => {
    const releaseDate = content.releaseDate;

    if (
      !content.contentFileId &&
      moment(releaseDate).isAfter(start) &&
      moment(releaseDate).isBefore(end) &&
      isBefore(content.releaseDate) &&
      !queueDetails.some((details) => details.contentIds?.includes(content.id))
    ) {
      acc.push(content.id);
    }

    return acc;
  }, []);
};

export default function CalendarMissingContentSearchButton() {
  const executeCommand = useExecuteCommand();
  const searchMissingContentIds = useCalendarSearchMissingContentIds();
  const missingContentIds = useMissingContentIdsSelector();

  const isSearchingContents = useCommandExecuting(CommandNames.ContentSearch, {
    contentIds: searchMissingContentIds,
  });

  const isSearchingForMissing =
    !!searchMissingContentIds && isSearchingContents;

  const handlePress = useCallback(() => {
    setCalendarSearchMissingContentIds(missingContentIds);

    executeCommand({
      name: CommandNames.ContentSearch,
      contentIds: missingContentIds,
    });
  }, [missingContentIds, executeCommand]);

  return (
    <PageToolbarButton
      label={translate('SearchForMissing')}
      iconName={icons.SEARCH}
      isDisabled={!missingContentIds.length}
      isSpinning={isSearchingForMissing}
      onPress={handlePress}
    />
  );
}
