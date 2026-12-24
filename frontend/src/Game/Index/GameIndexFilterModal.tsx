import React, { useCallback } from 'react';
import FilterModal, { FilterModalProps } from 'Components/Filter/FilterModal';
import Game from 'Game/Game';
import { setGameOption } from 'Game/gameOptionsStore';
import useGames, { FILTER_BUILDER } from 'Game/useGames';

type GameIndexFilterModalProps = FilterModalProps<Game>;

export default function GameIndexFilterModal(props: GameIndexFilterModalProps) {
  const { data: sectionItems } = useGames();

  const dispatchSetFilter = useCallback(
    ({ selectedFilterKey }: { selectedFilterKey: string | number }) => {
      setGameOption('selectedFilterKey', selectedFilterKey);
    },
    []
  );

  return (
    <FilterModal
      {...props}
      sectionItems={sectionItems}
      filterBuilderProps={FILTER_BUILDER}
      customFilterType="series"
      dispatchSetFilter={dispatchSetFilter}
    />
  );
}
