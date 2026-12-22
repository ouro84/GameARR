import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRowButton from 'Components/Table/TableRowButton';
import Episode from 'Episode/Episode';
import { SelectStateInputProps } from 'typings/props';
import padNumber from 'Utilities/Number/padNumber';

interface SelectEpisodeRowProps {
  id: number;
  seasonNumber?: number;
  episodeNumber: number;
  title: string;
  releaseDate?: string;
  isSelected?: boolean;
}

function SelectEpisodeRow({
  id,
  seasonNumber,
  episodeNumber,
  title,
  releaseDate,
}: SelectEpisodeRowProps) {
  const { toggleSelected, useIsSelected } = useSelect<Episode>();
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
        {seasonNumber === undefined
          ? episodeNumber
          : `${seasonNumber}x${padNumber(episodeNumber, 2)}`}
      </TableRowCell>

      <TableRowCell>{title}</TableRowCell>

      <RelativeDateCell date={releaseDate} />
    </TableRowButton>
  );
}

export default SelectEpisodeRow;
