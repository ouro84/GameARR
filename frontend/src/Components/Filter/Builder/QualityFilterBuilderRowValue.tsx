import React, { useMemo } from 'react';
import { useQualityDefinitions } from 'Settings/Quality/Definition/useQualityDefinitions';
import FilterBuilderRowValue, {
  FilterBuilderRowValueProps,
} from './FilterBuilderRowValue';

type QualityFilterBuilderRowValueProps<T> = Omit<
  FilterBuilderRowValueProps<T, number, string>,
  'tagList'
>;

function QualityFilterBuilderRowValue<T>(
  props: QualityFilterBuilderRowValueProps<T>
) {
  const { data } = useQualityDefinitions();

  const tagList = useMemo(() => {
    return data.map(({ quality }) => quality);
  }, [data]);

  return <FilterBuilderRowValue {...props} tagList={tagList} />;
}

export default QualityFilterBuilderRowValue;
