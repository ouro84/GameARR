import { useSortable } from '@dnd-kit/react/sortable';
import React from 'react';
import SortableHandle, {
  SortableHandleOption,
} from 'Components/Sortable/SortableHandle';
import translate from 'Utilities/String/translate';
import PreferenceListItem from './PreferenceListItem';
import styles from './SortablePreferenceListItem.module.css';

interface SortablePreferenceListItemProps {
  label: string;
  index: number;
  isLast: boolean;
  onAllowedChange: (label: string, isAllowed: boolean, index: number) => void;
  onMove: (label: string, offset: number) => void;
}

function SortablePreferenceListItem({
  label,
  index,
  isLast,
  onAllowedChange,
  onMove,
}: SortablePreferenceListItemProps) {
  const { ref, handleRef, isDragging } = useSortable({ id: label, index });

  const moveOptions: SortableHandleOption[] = [
    {
      isDisabled: index === 0,
      label: translate('MoveItemUp', { item: label }),
      onPress: () => onMove(label, -1),
    },
    {
      isDisabled: isLast,
      label: translate('MoveItemDown', { item: label }),
      onPress: () => onMove(label, 1),
    },
  ];

  return (
    <PreferenceListItem
      ref={ref}
      className={isDragging ? styles.isDragging : undefined}
      label={label}
      index={index}
      isAllowed={true}
      onAllowedChange={onAllowedChange}
    >
      <SortableHandle
        className={styles.dragHandle}
        handleRef={handleRef}
        label={label}
        options={moveOptions}
      />
    </PreferenceListItem>
  );
}

export default SortablePreferenceListItem;
