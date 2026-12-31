import React from 'react';
import ContentReleaseCriteria from 'Content/ContentReleaseCriteria';
import { useContentFile } from './ContentFileProvider';

interface ContentFileReleaseCriteriaProps {
  contentFileId: number | undefined;
}

function ContentFileReleaseCriteria({
  contentFileId,
}: ContentFileReleaseCriteriaProps) {
  const contentFile = useContentFile(contentFileId);

  return <ContentReleaseCriteria criteria={contentFile?.criteria} />;
}

export default ContentFileReleaseCriteria;
