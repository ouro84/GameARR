import React from 'react';
import Modal from 'Components/Modal/Modal';
import OrganizeGamesModalContent, {
  OrganizeGamesModalContentProps,
} from './OrganizeGamesModalContent';

interface OrganizeGamesModalProps extends OrganizeGamesModalContentProps {
  isOpen: boolean;
}

function OrganizeGamesModal(props: OrganizeGamesModalProps) {
  const { isOpen, onModalClose, ...otherProps } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <OrganizeGamesModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default OrganizeGamesModal;
