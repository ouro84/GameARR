import React from 'react';
import Label from 'Components/Label';
import ContentQuality from 'Content/ContentQuality';
import translate from 'Utilities/String/translate';
import { useContentFile } from './ContentFileProvider';

interface ContentFileQualityProps {
  contentFileId: number | undefined;
}

function ContentFileQuality({ contentFileId }: ContentFileQualityProps) {
  const contentFile = useContentFile(contentFileId);

  if (!contentFile?.quality) {
    return <Label>{translate('Unknown')}</Label>;
  }

  return <ContentQuality quality={contentFile.quality} />;
}

export default ContentFileQuality;
