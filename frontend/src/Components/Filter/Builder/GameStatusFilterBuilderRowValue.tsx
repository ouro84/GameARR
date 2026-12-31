import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const statusTagList = [
  {
    id: 'released',
    get name() {
      return translate('Released');
    },
  },
  {
    id: 'upcoming',
    get name() {
      return translate('Upcoming');
    },
  },
  {
    id: 'cancelled',
    get name() {
      return translate('Cancelled');
    },
  },
  {
    id: 'deleted',
    get name() {
      return translate('Deleted');
    },
  },
];

type GameStatusFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function GameStatusFilterBuilderRowValue<T>(
  props: GameStatusFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={statusTagList} {...props} />;
}

export default GameStatusFilterBuilderRowValue;
