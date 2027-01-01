import React from 'react';
import { useAppDimension } from 'App/appStore';
import Icon, { IconName } from 'Components/Icon';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import SpinnerIcon from 'Components/SpinnerIcon';
import { align, icons } from 'Helpers/Props';
import styles from './GamePorts.module.css';

export interface GameContentAction {
  icon: IconName;
  text: string;
  label: string;
  isDisabled?: boolean;
  isSpinning?: boolean;
  onPress: () => void;
}

interface GameContentActionsProps {
  menuLabel: string;
  searchActions: GameContentAction[];
  menuActions?: GameContentAction[];
}

function GameContentActions({
  menuLabel,
  searchActions,
  menuActions = [],
}: GameContentActionsProps) {
  const isSmallScreen = useAppDimension('isSmallScreen');

  const buttons = isSmallScreen ? [] : searchActions;
  const menuItems = isSmallScreen
    ? [...searchActions, ...menuActions]
    : menuActions;

  return (
    <div className={styles.actions}>
      {buttons.map(({ icon, text, label, ...otherProps }) => (
        <SpinnerIconButton
          key={text}
          className={styles.actionButton}
          name={icon}
          size={18}
          title={label}
          aria-label={label}
          {...otherProps}
        />
      ))}

      {menuItems.length ? (
        <Menu alignMenu={align.RIGHT} enforceMaxHeight={false}>
          <MenuButton
            className={styles.actionButton}
            title={menuLabel}
            aria-label={menuLabel}
          >
            <Icon name={icons.ACTIONS} size={18} />
          </MenuButton>

          <MenuContent>
            {menuItems.map(
              ({ icon, text, label, isDisabled, isSpinning, onPress }) => (
                <MenuItem
                  key={text}
                  aria-label={label}
                  isDisabled={isDisabled || isSpinning}
                  onPress={onPress}
                >
                  <SpinnerIcon name={icon} isSpinning={isSpinning} />
                  {text}
                </MenuItem>
              )
            )}
          </MenuContent>
        </Menu>
      ) : null}
    </div>
  );
}

export default GameContentActions;
