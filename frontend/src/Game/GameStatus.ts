import { GameStatus } from 'Game/Game';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

export function getGameStatusDetails(status: GameStatus) {
  let statusDetails = {
    icon: icons.GAME,
    title: translate('Released'),
    message: translate('ReleasedGameDescription'),
  };

  if (status === 'deleted') {
    statusDetails = {
      icon: icons.GAME_DELETED,
      title: translate('Deleted'),
      message: translate('DeletedGameDescription'),
    };
  } else if (status === 'cancelled') {
    statusDetails = {
      icon: icons.GAME_CANCELLED,
      title: translate('Cancelled'),
      message: translate('CancelledGameDescription'),
    };
  } else if (status === 'upcoming') {
    statusDetails = {
      icon: icons.GAME,
      title: translate('Upcoming'),
      message: translate('UpcomingGameDescription'),
    };
  }

  return statusDetails;
}
