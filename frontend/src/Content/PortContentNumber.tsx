import React from 'react';
import ContentNumber, { ContentNumberProps } from './ContentNumber';

function PortContentNumber(props: ContentNumberProps) {
  return <ContentNumber showPlatformId={true} {...props} />;
}

export default PortContentNumber;
