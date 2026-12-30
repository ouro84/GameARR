import moment, { Moment } from 'moment-timezone';
import { CalendarStatus } from 'typings/Calendar';

function getStatusStyle(
  hasFile: boolean,
  downloading: boolean,
  startTime: Moment | undefined,
  isMonitored: boolean
): CalendarStatus {
  if (hasFile) {
    return 'downloaded';
  }

  if (downloading) {
    return 'downloading';
  }

  if (!isMonitored) {
    return 'unmonitored';
  }

  if (!startTime || moment().isBefore(startTime)) {
    return 'unreleased';
  }

  return 'missing';
}

export default getStatusStyle;
