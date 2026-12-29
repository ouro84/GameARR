import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './SelectPortRow.module.css';

interface SelectPortRowProps {
  platformId: number;
  isSelected?: boolean;
  onPortSelect(platformId: number): unknown;
}

function SelectPortRow(props: SelectPortRowProps) {
  const { platformId, isSelected, onPortSelect } = props;

  const onPortSelectWrapper = useCallback(() => {
    onPortSelect(platformId);
  }, [platformId, onPortSelect]);

  return (
    <Link className={styles.port} component="div" onPress={onPortSelectWrapper}>
      {isSelected === undefined ? null : (
        <Icon
          className={styles.selectIcon}
          name={isSelected ? icons.CHECK_SQUARE : icons.SQUARE}
        />
      )}
      {translate('PortNumberToken', { platformId })}
    </Link>
  );
}

export default SelectPortRow;
