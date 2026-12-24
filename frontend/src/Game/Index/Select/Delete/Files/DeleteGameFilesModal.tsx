import React from 'react';
import Modal from 'Components/Modal/Modal';
import DeleteGameFilesModalContent, {
  DeleteGameFilesModalContentProps,
} from './DeleteGameFilesModalContent';

interface DeleteGameFilesModalProps extends DeleteGameFilesModalContentProps {
  isOpen: boolean;
}

function DeleteGameFilesModal(props: DeleteGameFilesModalProps) {
  const { isOpen, onModalClose } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <DeleteGameFilesModalContent onModalClose={onModalClose} />
    </Modal>
  );
}

export default DeleteGameFilesModal;
