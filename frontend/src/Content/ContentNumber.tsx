import React from 'react';
import padNumber from 'Utilities/Number/padNumber';
import styles from './ContentNumber.module.css';

export interface ContentNumberProps {
  platformId: number;
  contentNumber: number;
  showPlatformId?: boolean;
}

function ContentNumber(props: ContentNumberProps) {
  const { platformId, contentNumber, showPlatformId = false } = props;

  return (
    <span className={styles.contentNumber}>
      <span>
        {showPlatformId && platformId != null && (
          <>
            {platformId}
            <span className={styles.separator}>x</span>
          </>
        )}

        {showPlatformId ? padNumber(contentNumber, 2) : contentNumber}
      </span>
    </span>
  );
}

export default ContentNumber;
