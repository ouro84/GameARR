import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import PortInteractiveSearchModalContent, {
  PortInteractiveSearchModalContentProps,
} from './PortInteractiveSearchModalContent';

interface PortInteractiveSearchModalProps
  extends PortInteractiveSearchModalContentProps {
  isOpen: boolean;
}

function PortInteractiveSearchModal(props: PortInteractiveSearchModalProps) {
  const { isOpen, contentCount, gameId, platformId, onModalClose } = props;

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={false}
      onModalClose={onModalClose}
    >
      <PortInteractiveSearchModalContent
        contentCount={contentCount}
        gameId={gameId}
        platformId={platformId}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default PortInteractiveSearchModal;
