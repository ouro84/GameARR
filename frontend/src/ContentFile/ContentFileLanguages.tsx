import React from 'react';
import ContentLanguages from 'Content/ContentLanguages';
import { useContentFile } from './ContentFileProvider';

interface ContentFileLanguagesProps {
  contentFileId: number | undefined;
}

function ContentFileLanguages({ contentFileId }: ContentFileLanguagesProps) {
  const contentFile = useContentFile(contentFileId);

  return <ContentLanguages languages={contentFile?.languages ?? []} />;
}

export default ContentFileLanguages;
