import { GameMonitor } from 'Game/Game';
import translate from 'Utilities/String/translate';

interface MonitorOption {
  key: GameMonitor;
  value: string;
}

const monitorOptions: MonitorOption[] = [
  {
    key: 'all',
    get value() {
      return translate('MonitorAllContents');
    },
  },
  {
    key: 'future',
    get value() {
      return translate('MonitorFutureContents');
    },
  },
  {
    key: 'missing',
    get value() {
      return translate('MonitorMissingContents');
    },
  },
  {
    key: 'existing',
    get value() {
      return translate('MonitorExistingContents');
    },
  },
  {
    key: 'recent',
    get value() {
      return translate('MonitorRecentContents');
    },
  },
  {
    key: 'none',
    get value() {
      return translate('MonitorNoContents');
    },
  },
];

export default monitorOptions;
