import React, { useCallback, useState } from 'react';
import Modal from 'Components/Modal/Modal';
import ContentDetailsTab from 'Content/ContentDetailsTab';
import { ContentEntity } from 'Content/useContent';
import { sizes } from 'Helpers/Props';
import ContentDetailsModalContent from './ContentDetailsModalContent';

interface ContentDetailsModalProps {
  isOpen: boolean;
  contentId: number;
  contentEntity: ContentEntity;
  gameId: number;
  contentTitle: string;
  isSaving?: boolean;
  selectedTab?: ContentDetailsTab;
  startInteractiveSearch?: boolean;
  onModalClose(): void;
}

function ContentDetailsModal(props: ContentDetailsModalProps) {
  const { selectedTab, isOpen, onModalClose, ...otherProps } = props;

  const [closeOnBackgroundClick, setCloseOnBackgroundClick] = useState(
    selectedTab !== 'search'
  );

  const handleTabChange = useCallback(
    (isSearch: boolean) => {
      setCloseOnBackgroundClick(!isSearch);
    },
    [setCloseOnBackgroundClick]
  );

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={closeOnBackgroundClick}
      onModalClose={onModalClose}
    >
      <ContentDetailsModalContent
        {...otherProps}
        selectedTab={selectedTab}
        onTabChange={handleTabChange}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default ContentDetailsModal;
