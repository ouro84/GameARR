import classNames from 'classnames';
import React, {
  ButtonHTMLAttributes,
  ForwardedRef,
  forwardRef,
  MouseEvent,
  RefCallback,
  useCallback,
  useRef,
} from 'react';
import Icon from 'Components/Icon';
import Menu from 'Components/Menu/Menu';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './SortableHandle.module.css';

export interface SortableHandleOption {
  isDisabled?: boolean;
  label: string;
  onPress: () => void;
}

interface SortableHandleProps {
  className?: string;
  handleRef: RefCallback<Element>;
  label: string;
  options: SortableHandleOption[];
}

interface SortableHandleButtonProps
  extends ButtonHTMLAttributes<HTMLButtonElement> {
  onPress?: () => void;
}

const SortableHandleButton = forwardRef(
  (
    { onPress, ...props }: SortableHandleButtonProps,
    ref: ForwardedRef<HTMLButtonElement>
  ) => {
    const handleClick = useCallback(
      (event: MouseEvent<HTMLButtonElement>) => {
        event.stopPropagation();
        onPress?.();
      },
      [onPress]
    );

    return <button ref={ref} onClick={handleClick} {...props} />;
  }
);

function SortableHandle({
  className,
  handleRef,
  label,
  options,
}: SortableHandleProps) {
  const buttonRef = useRef<HTMLButtonElement>(null);

  // The focus stays on the moved item. In a modal, the focus lock would send it to the first button.
  const moveOptions = options.map((option) => ({
    ...option,
    onPress: () => {
      option.onPress();
      buttonRef.current?.focus();
    },
  }));

  return (
    <div className={classNames(styles.controls, className)}>
      <span
        ref={handleRef as RefCallback<HTMLSpanElement>}
        className={styles.button}
        role="presentation"
        tabIndex={-1}
        aria-hidden={true}
        title={translate('ReorderItem', { item: label })}
      >
        <Icon name={icons.GRIP} size={16} aria-hidden={true} />
      </span>

      <Menu className={styles.menu} alignMenu="right">
        <SortableHandleButton
          ref={buttonRef}
          className={styles.button}
          type="button"
          aria-label={translate('MoveItem', { item: label })}
        >
          <Icon name={icons.REORDER} size={16} aria-hidden={true} />
        </SortableHandleButton>

        <MenuContent>
          {moveOptions.map((option) => (
            <MenuItem
              key={option.label}
              isDisabled={option.isDisabled}
              onPress={option.onPress}
            >
              {option.label}
            </MenuItem>
          ))}
        </MenuContent>
      </Menu>
    </div>
  );
}

export default SortableHandle;
