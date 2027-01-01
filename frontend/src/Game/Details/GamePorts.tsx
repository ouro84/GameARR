import React, { useCallback } from 'react';
import { useQueueDetails } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useAppDimension } from 'App/appStore';
import Icon from 'Components/Icon';
import SectionHeading from 'Components/SectionHeading';
import Column from 'Components/Table/Column';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Content from 'Content/Content';
import useContentFiles from 'ContentFile/useContentFiles';
import { useGame } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import useGetPlatformName from 'Platform/useGetPlatformName';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import translate from 'Utilities/String/translate';
import { setGamePortSort, useGamePortOptions } from './gamePortOptionsStore';
import GamePortRow from './GamePortRow';
import GamePortTag from './GamePortTag';
import getGamePorts, {
  contentStates,
  GameContent,
  GamePort,
} from './getGamePorts';
import styles from './GamePorts.module.css';

const COLUMNS: Column[] = [
  {
    name: 'monitored',
    label: React.createElement(Icon, {
      name: icons.MONITORED,
      title: () => translate('Monitored'),
    }),
    isVisible: true,
  },
  {
    name: 'platform',
    label: () => translate('Platform'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'state',
    label: () => translate('Status'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'file',
    label: () => translate('File'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'size',
    label: () => translate('Size'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'releaseDate',
    label: () => translate('ReleaseDate'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'actions',
    label: () => translate('Actions'),
    isVisible: true,
  },
];

const SORT_PREDICATES = {
  platform: ({ platform }: GamePort) => platform.toLowerCase(),

  state: ({ state }: GamePort) => contentStates.indexOf(state),

  file: ({ contentFile, queueItem }: GamePort) =>
    contentFile?.relativePath ?? queueItem?.title,

  size: ({ contentFile, queueItem }: GamePort) =>
    (contentFile ?? queueItem)?.size,

  releaseDate: ({ content }: GamePort) => content.releaseDate,
};

function isInTable({ content, state }: GameContent) {
  return (
    content.monitored || !!content.contentFileId || state === 'downloading'
  );
}

interface GamePortsProps {
  gameId: number;
  contents: ReadonlyArray<Content>;
}

function GamePorts({ gameId, contents }: GamePortsProps) {
  const { monitored: gameMonitored } = useGame(gameId)!;
  const { data: contentFiles } = useContentFiles({ gameId });
  const queue = useQueueDetails();
  const getPlatformName = useGetPlatformName();
  const isSmallScreen = useAppDimension('isSmallScreen');
  const { sortKey, sortDirection } = useGamePortOptions();

  const { data: ports } = clientSideFilterAndSort<
    GamePort,
    null,
    typeof SORT_PREDICATES
  >(
    getGamePorts({
      contents,
      contentFiles,
      queue,
      gameMonitored,
      getPlatformName,
    }),
    {
      sortKey,
      sortDirection,
      secondarySortKey: 'platform',
      secondarySortDirection: 'ascending',
      sortPredicates: SORT_PREDICATES,
    }
  );

  // A DLC can be monitored or have a file while its base game does not
  const portsInTable = ports.filter((port) =>
    [port, ...port.dlcs].some(isInTable)
  );
  const otherPorts = ports.filter((port) => !portsInTable.includes(port));

  const handleSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setGamePortSort({ sortKey, sortDirection });
    },
    []
  );

  const rows = portsInTable.map((port) => (
    <GamePortRow key={port.id} port={port} />
  ));

  return (
    <section>
      <SectionHeading title={translate('Ports')} />

      {rows.length ? (
        <div className={styles.card}>
          {isSmallScreen ? (
            <ul className={styles.list}>{rows}</ul>
          ) : (
            <Table
              columns={COLUMNS}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onSortPress={handleSortPress}
            >
              <TableBody>{rows}</TableBody>
            </Table>
          )}
        </div>
      ) : (
        <p className={styles.noPorts}>{translate('NoMonitoredPorts')}</p>
      )}

      {otherPorts.length ? (
        <div className={styles.otherPorts}>
          <h3 className={styles.otherPortsTitle}>
            {translate('OtherPlatformsNotMonitored')}
          </h3>

          <ul className={styles.tags}>
            {otherPorts.map((port) => (
              <GamePortTag key={port.id} port={port} />
            ))}
          </ul>
        </div>
      ) : null}
    </section>
  );
}

export default GamePorts;
