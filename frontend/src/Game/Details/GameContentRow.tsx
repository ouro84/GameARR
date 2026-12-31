import classNames from 'classnames';
import React, { ReactNode } from 'react';
import { useAppDimension } from 'App/appStore';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableRow from 'Components/Table/TableRow';
import getReleaseCriteriaSummary from 'Content/getReleaseCriteriaSummary';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import GameContentActions, { GameContentAction } from './GameContentActions';
import GameContentState from './GameContentState';
import { GameContent } from './getGamePorts';
import styles from './GamePorts.module.css';

interface GameContentRowProps {
  item: GameContent;
  isDlc?: boolean;
  name: ReactNode;
  monitorButton: ReactNode;
  menuLabel: string;
  searchActions: GameContentAction[];
  menuActions?: GameContentAction[];
}

// A row of the table, or an item of the list on a small screen
function GameContentRow({
  item,
  isDlc = false,
  name,
  monitorButton,
  menuLabel,
  searchActions,
  menuActions,
}: GameContentRowProps) {
  const isSmallScreen = useAppDimension('isSmallScreen');
  const { content, contentFile, queueItem } = item;

  // Without a file yet, the release being downloaded is shown
  const release = contentFile ?? queueItem;
  const releaseName = contentFile?.relativePath ?? queueItem?.title;
  const size = release?.size ? formatBytes(release.size) : null;

  const state = <GameContentState item={item} />;

  const file = release ? (
    <>
      <div className={styles.fileName} title={contentFile?.path}>
        {releaseName}
      </div>

      <div className={styles.secondary}>
        {getReleaseCriteriaSummary(release.criteria)}
      </div>
    </>
  ) : (
    <span className={styles.secondary}>{translate('None')}</span>
  );

  const actions = (
    <GameContentActions
      menuLabel={menuLabel}
      searchActions={searchActions}
      menuActions={menuActions}
    />
  );

  if (isSmallScreen) {
    return (
      <li className={classNames(styles.item, isDlc && styles.dlc)}>
        {monitorButton}

        <div className={styles.itemContent}>
          <div className={styles.itemHeader}>
            <div className={styles.itemName}>{name}</div>

            <RelativeDateCell
              className={styles.secondary}
              component="span"
              date={content.releaseDate}
            />
          </div>

          {state}

          <div>
            {file}
            {size ? <div className={styles.secondary}>{size}</div> : null}
          </div>
        </div>

        {actions}
      </li>
    );
  }

  return (
    <TableRow className={classNames(styles.row, isDlc && styles.dlc)}>
      <TableRowCell className={styles.monitoredCell}>
        {monitorButton}
      </TableRowCell>

      <TableRowCell className={styles.nameCell}>{name}</TableRowCell>

      <TableRowCell className={styles.stateCell}>{state}</TableRowCell>

      <TableRowCell className={styles.fileCell}>{file}</TableRowCell>

      <TableRowCell className={styles.sizeCell}>{size}</TableRowCell>

      <RelativeDateCell
        className={styles.dateCell}
        date={content.releaseDate}
      />

      <TableRowCell className={styles.actionsCell}>{actions}</TableRowCell>
    </TableRow>
  );
}

export default GameContentRow;
