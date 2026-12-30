import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './ImportGameTitle.module.css';

interface ImportGameTitleProps {
  title: string;
  year: number;
  publisher?: string;
  isExistingGame: boolean;
}

function ImportGameTitle({
  title,
  year,
  publisher,
  isExistingGame,
}: ImportGameTitleProps) {
  return (
    <div className={styles.titleContainer}>
      <div className={styles.title}>{title}</div>

      {year > 0 && !title.includes(String(year)) ? (
        <span className={styles.year}>({year})</span>
      ) : null}

      {publisher ? <Label dot={false}>{publisher}</Label> : null}

      {isExistingGame ? (
        <Label kind={kinds.WARNING}>{translate('Existing')}</Label>
      ) : null}
    </div>
  );
}

export default ImportGameTitle;
