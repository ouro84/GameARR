import classNames from 'classnames';
import React, {
  ForwardedRef,
  forwardRef,
  ReactNode,
  useCallback,
  useId,
} from 'react';
import CheckInput from 'Components/Form/CheckInput';
import { CheckInputChanged } from 'typings/inputs';
import styles from './PreferenceListItem.module.css';

interface PreferenceListItemProps {
  className?: string;
  label: string;
  index: number;
  isAllowed: boolean;
  children?: ReactNode;
  onAllowedChange: (label: string, isAllowed: boolean, index: number) => void;
}

const PreferenceListItem = forwardRef(
  (
    {
      className,
      label,
      index,
      isAllowed,
      children,
      onAllowedChange,
    }: PreferenceListItemProps,
    ref: ForwardedRef<HTMLDivElement>
  ) => {
    const id = useId();

    const handleChange = useCallback(
      ({ value }: CheckInputChanged) => {
        onAllowedChange(label, value, index);
      },
      [label, index, onAllowedChange]
    );

    return (
      <div ref={ref} className={classNames(styles.item, className)}>
        <CheckInput
          id={id}
          containerClassName={styles.checkContainer}
          name={label}
          value={isAllowed}
          onChange={handleChange}
        />

        <label
          className={isAllowed ? styles.label : styles.refusedLabel}
          htmlFor={id}
        >
          {isAllowed ? <span className={styles.rank}>{index + 1}</span> : null}
          {label}
        </label>

        {children}
      </div>
    );
  }
);

export default PreferenceListItem;
