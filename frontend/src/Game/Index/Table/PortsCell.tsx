import React from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Popover from 'Components/Tooltip/Popover';
import { Season } from 'Game/Game';
import SeasonDetails from 'Game/Index/Select/PortPass/PortDetails';
import translate from 'Utilities/String/translate';
import styles from './PortsCell.module.css';

interface SeriesStatusCellProps {
  className: string;
  seriesId: number;
  seasonCount: number;
  seasons: Season[];
  isSelectMode: boolean;
}

function SeasonsCell(props: SeriesStatusCellProps) {
  const {
    className,
    seriesId,
    seasonCount,
    seasons,
    isSelectMode,
    ...otherProps
  } = props;

  return (
    <VirtualTableRowCell className={className} {...otherProps}>
      {isSelectMode ? (
        <Popover
          className={styles.seasonCount}
          anchor={seasonCount}
          title={translate('SeasonDetails')}
          body={<SeasonDetails seriesId={seriesId} seasons={seasons} />}
          position="left"
        />
      ) : (
        seasonCount
      )}
    </VirtualTableRowCell>
  );
}

export default SeasonsCell;
