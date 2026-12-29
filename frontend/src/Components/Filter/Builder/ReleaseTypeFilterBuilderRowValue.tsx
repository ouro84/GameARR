import React from 'react';
import translate from 'Utilities/String/translate';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

const releaseTypeList = [
  {
    id: 'unknown',
    get name() {
      return translate('Unknown');
    },
  },
  {
    id: 'singleContent',
    get name() {
      return translate('SingleContent');
    },
  },
  {
    id: 'multiContent',
    get name() {
      return translate('MultiContent');
    },
  },
  {
    id: 'fullPort',
    get name() {
      return translate('PortPack');
    },
  },
  {
    id: 'multiPort',
    get name() {
      return translate('MultiPortPack');
    },
  },
];

type ReleaseTypeFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, string, string>,
  'tagList'
>;

function ReleaseTypeFilterBuilderRowValue<T>(
  props: ReleaseTypeFilterBuilderRowValueProps<T>
) {
  return <FilterBuilderRowValue tagList={releaseTypeList} {...props} />;
}

export default ReleaseTypeFilterBuilderRowValue;
