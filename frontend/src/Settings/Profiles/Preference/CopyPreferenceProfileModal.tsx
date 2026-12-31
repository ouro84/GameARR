import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import CopyPreferenceProfileModalContent, {
  CopyPreferenceProfileModalContentProps,
} from './CopyPreferenceProfileModalContent';

interface CopyPreferenceProfileModalProps
  extends CopyPreferenceProfileModalContentProps {
  isOpen: boolean;
}

function CopyPreferenceProfileModal({
  isOpen,
  onModalClose,
  ...otherProps
}: CopyPreferenceProfileModalProps) {
  return (
    <Modal isOpen={isOpen} size={sizes.MEDIUM} onModalClose={onModalClose}>
      <CopyPreferenceProfileModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default CopyPreferenceProfileModal;
