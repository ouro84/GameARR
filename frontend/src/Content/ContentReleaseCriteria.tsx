import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import ReleaseCriteria from 'typings/ReleaseCriteria';
import getReleaseCriteriaSummary from './getReleaseCriteriaSummary';

interface ContentReleaseCriteriaProps {
  className?: string;
  title?: string;
  criteria?: ReleaseCriteria;
  isCutoffNotMet?: boolean;
}

function ContentReleaseCriteria({
  className,
  title,
  criteria,
  isCutoffNotMet,
}: ContentReleaseCriteriaProps) {
  return (
    <Label
      className={className}
      kind={isCutoffNotMet ? kinds.INVERSE : kinds.DEFAULT}
      title={title}
    >
      {getReleaseCriteriaSummary(criteria)}
    </Label>
  );
}

export default ContentReleaseCriteria;
