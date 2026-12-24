import React from 'react';
import Modal from 'Components/Modal/Modal';
import EditGamesModalContent, {
  EditGamesModalContentProps,
} from './EditGamesModalContent';

interface EditGamesModalProps extends EditGamesModalContentProps {
  isOpen: boolean;
}

function EditGamesModal({
  isOpen,
  onSavePress,
  onModalClose,
}: EditGamesModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <EditGamesModalContent
        onSavePress={onSavePress}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default EditGamesModal;
