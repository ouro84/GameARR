import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectPortModalContent from './SelectPortModalContent';

interface SelectPortModalProps {
  isOpen: boolean;
  modalTitle: string;
  gameId?: number;
  selectedPlatformIds?: number[];
  onPortSelect?(platformId: number): void;
  onPortsSelect?(platformIds: number[]): void;
  onModalClose(): void;
}

function SelectPortModal(props: SelectPortModalProps) {
  const {
    isOpen,
    modalTitle,
    gameId,
    selectedPlatformIds,
    onPortSelect,
    onPortsSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectPortModalContent
        modalTitle={modalTitle}
        gameId={gameId}
        selectedPlatformIds={selectedPlatformIds}
        onPortSelect={onPortSelect}
        onPortsSelect={onPortsSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectPortModal;
