import React, { useCallback, useState } from 'react';
import Link from 'Components/Link/Link';
import ContentDetailsModal from 'Content/ContentDetailsModal';
import { ContentEntity } from 'Content/useContent';
import styles from './ContentTitleLink.module.css';

interface ContentTitleLinkProps {
  contentId: number;
  gameId: number;
  contentEntity: ContentEntity;
  contentTitle: string;
}

function ContentTitleLink(props: ContentTitleLinkProps) {
  const { contentTitle, ...otherProps } = props;
  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);
  const handleLinkPress = useCallback(() => {
    setIsDetailsModalOpen(true);
  }, [setIsDetailsModalOpen]);
  const handleModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
  }, [setIsDetailsModalOpen]);

  return (
    <div className={styles.container}>
      <Link className={styles.link} onPress={handleLinkPress}>
        {contentTitle}
      </Link>

      <ContentDetailsModal
        isOpen={isDetailsModalOpen}
        contentTitle={contentTitle}
        {...otherProps}
        onModalClose={handleModalClose}
      />
    </div>
  );
}

export default ContentTitleLink;
