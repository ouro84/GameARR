import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRowButton from 'Components/Table/TableRowButton';
import Episode from 'Episode/Episode';
import { icons, kinds } from 'Helpers/Props';
import { SelectStateInputProps } from 'typings/props';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import Icon from '../../Components/Icon';
import styles from './SelectEpisodeRow.module.css';

interface SelectEpisodeRowProps {
  id: number;
  seasonNumber?: number;
  episodeNumber: number;
  absoluteEpisodeNumber: number | undefined;
  title: string;
  airDateUtc?: string;
  isAnime: boolean;
  isSelected?: boolean;
}

function SelectEpisodeRow({
  id,
  seasonNumber,
  episodeNumber,
  absoluteEpisodeNumber,
  title,
  airDateUtc,
  isAnime,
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

  const warningMessage =
    isAnime && !absoluteEpisodeNumber
      ? translate('EpisodeMissingAbsoluteNumber')
      : null;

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
        {isAnime && !!absoluteEpisodeNumber
          ? ` (${absoluteEpisodeNumber})`
          : ''}
        {warningMessage ? (
          <Icon
            className={styles.warning}
            name={icons.WARNING}
            kind={kinds.WARNING}
            title={warningMessage}
          />
        ) : null}
      </TableRowCell>

      <TableRowCell>{title}</TableRowCell>

      <RelativeDateCell date={airDateUtc} />
    </TableRowButton>
  );
}

export default SelectEpisodeRow;
