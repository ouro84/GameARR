import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import EditPreferenceProfileModalContent from './EditPreferenceProfileModalContent';

interface EditPreferenceProfileModalProps {
  id: number;
  isOpen: boolean;
  onModalClose: () => void;
}

function EditPreferenceProfileModal({
  id,
  isOpen,
  onModalClose,
}: EditPreferenceProfileModalProps) {
  return (
    <Modal isOpen={isOpen} size={sizes.EXTRA_LARGE} onModalClose={onModalClose}>
      <EditPreferenceProfileModalContent id={id} onModalClose={onModalClose} />
    </Modal>
  );
}

export default EditPreferenceProfileModal;
