import React, { useCallback, useMemo, useState } from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { Port } from 'Game/Game';
import { useGame } from 'Game/useGames';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import SelectPortRow from './SelectPortRow';

interface SelectPortModalContentProps {
  gameId?: number;
  modalTitle: string;
  selectedPlatformIds?: number[];
  onPortSelect?(platformId: number): void;
  onPortsSelect?(platformIds: number[]): void;
  onModalClose(): void;
}

function SelectPortModalContent(props: SelectPortModalContentProps) {
  const {
    gameId,
    modalTitle,
    selectedPlatformIds = [],
    onPortSelect,
    onPortsSelect,
    onModalClose,
  } = props;
  const game = useGame(gameId);
  const [selected, setSelected] = useState(selectedPlatformIds);
  const ports = useMemo<Port[]>(() => {
    return game?.ports.slice(0).reverse() || [];
  }, [game]);

  const handlePortPress = useCallback(
    (platformId: number) => {
      if (!onPortsSelect) {
        onPortSelect?.(platformId);
        return;
      }

      setSelected((current) =>
        current.includes(platformId)
          ? current.filter((s) => s !== platformId)
          : [...current, platformId]
      );
    },
    [onPortSelect, onPortsSelect]
  );

  const handlePortsSelectPress = useCallback(() => {
    onPortsSelect?.([...selected].sort((a, b) => a - b));
  }, [selected, onPortsSelect]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate(
          onPortsSelect ? 'SelectSeasonsModalTitle' : 'SelectSeasonModalTitle',
          { modalTitle }
        )}
      </ModalHeader>

      <ModalBody>
        {ports.map((item) => {
          return (
            <SelectPortRow
              key={item.platformId}
              platformId={item.platformId}
              isSelected={
                onPortsSelect ? selected.includes(item.platformId) : undefined
              }
              onPortSelect={handlePortPress}
            />
          );
        })}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        {onPortsSelect ? (
          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selected.length}
            onPress={handlePortsSelectPress}
          >
            {translate('SelectSeasons')}
          </Button>
        ) : null}
      </ModalFooter>
    </ModalContent>
  );
}

export default SelectPortModalContent;
