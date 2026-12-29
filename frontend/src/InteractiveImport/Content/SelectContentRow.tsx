import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRowButton from 'Components/Table/TableRowButton';
import Content from 'Content/Content';
import { SelectStateInputProps } from 'typings/props';
import padNumber from 'Utilities/Number/padNumber';

interface SelectContentRowProps {
  id: number;
  platformId?: number;
  contentNumber: number;
  title: string;
  releaseDate?: string;
  isSelected?: boolean;
}

function SelectContentRow({
  id,
  platformId,
  contentNumber,
  title,
  releaseDate,
}: SelectContentRowProps) {
  const { toggleSelected, useIsSelected } = useSelect<Content>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  const handlePress = useCallback(() => {
    handleSelectedChange({ id, value: !isSelected, shiftKey: false });
  }, [id, isSelected, handleSelectedChange]);

  return (
    <TableRowButton onPress={handlePress}>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      <TableRowCell>
        {platformId === undefined
          ? contentNumber
          : `${platformId}x${padNumber(contentNumber, 2)}`}
      </TableRowCell>

      <TableRowCell>{title}</TableRowCell>

      <RelativeDateCell date={releaseDate} />
    </TableRowButton>
  );
}

export default SelectContentRow;
