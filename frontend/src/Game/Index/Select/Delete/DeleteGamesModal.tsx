import React from 'react';
import Modal from 'Components/Modal/Modal';
import DeleteGamesModalContent, {
  DeleteGamesModalContentProps,
} from './DeleteGamesModalContent';

interface DeleteGamesModalProps extends DeleteGamesModalContentProps {
  isOpen: boolean;
}

function DeleteGamesModal({
  isOpen,
  onDeletePress,
  onModalClose,
}: DeleteGamesModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <DeleteGamesModalContent
        onDeletePress={onDeletePress}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default DeleteGamesModal;
