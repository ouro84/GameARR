import React from 'react';
import Content from 'Content/Content';
import PortContentNumber from 'Content/PortContentNumber';
import formatPorts from 'Port/formatPorts';

interface ContentCellContentProps {
  contents: Content[];
  isFullPort: boolean;
  platformIds: number[];
}

export default function ContentCellContent({
  contents,
  isFullPort,
  platformIds,
}: ContentCellContentProps) {
  if (contents.length === 0) {
    return '-';
  }

  if (isFullPort && platformIds.length) {
    return formatPorts(platformIds);
  }

  if (contents.length === 1) {
    const content = contents[0];

    return (
      <PortContentNumber
        platformId={content.platformId}
        contentNumber={content.contentNumber}
      />
    );
  }

  const firstContent = contents[0];
  const lastContent = contents[contents.length - 1];

  return (
    <>
      <PortContentNumber
        platformId={firstContent.platformId}
        contentNumber={firstContent.contentNumber}
      />
      {' - '}
      <PortContentNumber
        platformId={lastContent.platformId}
        contentNumber={lastContent.contentNumber}
      />
    </>
  );
}
