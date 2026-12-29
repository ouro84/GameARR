import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectContentModalContent, {
  SelectedContent,
} from './SelectContentModalContent';

interface SelectContentModalProps {
  isOpen: boolean;
  selectedIds: number[] | string[];
  gameId?: number;
  platformIds?: number[];
  selectedDetails?: string;
  modalTitle: string;
  onContentsSelect(selectedContents: SelectedContent[]): void;
  onModalClose(): void;
}

function SelectContentModal(props: SelectContentModalProps) {
  const {
    isOpen,
    selectedIds,
    gameId,
    platformIds,
    selectedDetails,
    modalTitle,
    onContentsSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectContentModalContent
        selectedIds={selectedIds}
        gameId={gameId}
        platformIds={platformIds}
        selectedDetails={selectedDetails}
        modalTitle={modalTitle}
        onContentsSelect={onContentsSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectContentModal;
