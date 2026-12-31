import React from 'react';
import { CommandBody } from 'Commands/Command';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { useMultipleGames } from 'Game/useGames';
import useGetPlatformName from 'Platform/useGetPlatformName';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import styles from './QueuedTaskRowNameCell.module.css';

function formatTitles(titles: string[]) {
  if (!titles) {
    return null;
  }

  if (titles.length > 11) {
    return (
      <span title={titles.join(', ')}>
        {titles.slice(0, 10).join(', ')}, {titles.length - 10} more
      </span>
    );
  }

  return <span>{titles.join(', ')}</span>;
}

export interface QueuedTaskRowNameCellProps {
  commandName: string;
  body: CommandBody;
  clientUserAgent?: string;
}

export default function QueuedTaskRowNameCell(
  props: QueuedTaskRowNameCellProps
) {
  const { commandName, body, clientUserAgent } = props;
  const getPlatformName = useGetPlatformName();
  const gameIds = 'gameIds' in body ? [...body.gameIds] : [];

  if ('gameId' in body && body.gameId) {
    gameIds.push(body.gameId);
  }

  const games = useMultipleGames(gameIds);
  const sortedGames = games.sort(sortByProp('sortTitle'));

  return (
    <TableRowCell>
      <span className={styles.commandName}>
        {commandName}
        {sortedGames.length ? (
          <span> - {formatTitles(sortedGames.map((s) => s.title))}</span>
        ) : null}
        {'platformId' in body && body.platformId != null ? (
          <span>
            {' - '}
            {getPlatformName(body.platformId)}
          </span>
        ) : null}
      </span>

      {clientUserAgent ? (
        <span
          className={styles.userAgent}
          title={translate('TaskUserAgentTooltip')}
        >
          {translate('From')}: {clientUserAgent}
        </span>
      ) : null}
    </TableRowCell>
  );
}
