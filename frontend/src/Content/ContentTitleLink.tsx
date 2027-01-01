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
  // Shown instead of the title when the context names the content otherwise
  linkText?: string;
}

function ContentTitleLink(props: ContentTitleLinkProps) {
  const { contentTitle, linkText = contentTitle, ...otherProps } = props;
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
        {linkText}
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
