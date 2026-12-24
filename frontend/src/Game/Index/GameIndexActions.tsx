import React from 'react';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

interface GameIndexActionsProps {
  title: string;
  className?: string;
  tabIndex?: number;
  showSearchAction: boolean;
  isRefreshingGame: boolean;
  isSearchingGame: boolean;
  onRefreshPress: () => void;
  onSearchPress: () => void;
  onEditGamePress: () => void;
}

function GameIndexActions({
  title,
  className,
  tabIndex,
  showSearchAction,
  isRefreshingGame,
  isSearchingGame,
  onRefreshPress,
  onSearchPress,
  onEditGamePress,
}: GameIndexActionsProps) {
  const refreshLabel = translate('RefreshSeriesWithTitle', { title });
  const searchLabel = translate('SearchForMonitoredEpisodesWithTitle', {
    title,
  });
  const editLabel = translate('EditSeriesWithTitle', { title });

  return (
    <>
      <SpinnerIconButton
        className={className}
        name={icons.REFRESH}
        title={refreshLabel}
        aria-label={refreshLabel}
        isSpinning={isRefreshingGame}
        tabIndex={tabIndex}
        onPress={onRefreshPress}
      />

      {showSearchAction ? (
        <SpinnerIconButton
          className={className}
          name={icons.SEARCH}
          title={searchLabel}
          aria-label={searchLabel}
          isSpinning={isSearchingGame}
          tabIndex={tabIndex}
          onPress={onSearchPress}
        />
      ) : null}

      <IconButton
        className={className}
        name={icons.EDIT}
        title={editLabel}
        aria-label={editLabel}
        tabIndex={tabIndex}
        onPress={onEditGamePress}
      />
    </>
  );
}

export default GameIndexActions;
