import React from 'react';
import Modal from 'Components/Modal/Modal';
import EditGameModalContent, {
  EditGameModalContentProps,
} from './EditGameModalContent';

interface EditGameModalProps extends EditGameModalContentProps {
  isOpen: boolean;
}

function EditGameModal({
  isOpen,
  onModalClose,
  ...otherProps
}: EditGameModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <EditGameModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default EditGameModal;
