import React from 'react';
import Label from 'Components/Label';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import styles from './SelectGameRow.module.css';

interface SelectGameRowProps {
  title: string;
  igdbId: number;
  year: number;
}

function SelectGameRow({ title, year, igdbId }: SelectGameRowProps) {
  return (
    <>
      <VirtualTableRowCell className={styles.title}>
        {title}
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.year}>{year}</VirtualTableRowCell>

      <VirtualTableRowCell className={styles.igdbId}>
        <Label>{igdbId}</Label>
      </VirtualTableRowCell>
    </>
  );
}

export default SelectGameRow;
