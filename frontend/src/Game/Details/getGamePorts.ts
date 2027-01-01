import { orderBy } from 'lodash';
import ModelBase from 'App/ModelBase';
import Content from 'Content/Content';
import { ContentFile } from 'ContentFile/ContentFile';
import Queue from 'typings/Queue';
import isBefore from 'Utilities/Date/isBefore';

const BASE_GAME_NUMBER = 1;

// From the first to the last in the table when it is sorted by state
export const contentStates = [
  'downloading',
  'toUpgrade',
  'downloaded',
  'unreleased',
  'missing',
  'unmonitored',
] as const;

export type ContentState = (typeof contentStates)[number];

export interface GameContent extends ModelBase {
  content: Content;
  contentFile?: ContentFile;
  queueItem?: Queue;
  state: ContentState;
}

export interface GamePort extends GameContent {
  platform: string;
  dlcs: GameContent[];
}

interface GetGamePortsOptions {
  contents: ReadonlyArray<Content>;
  contentFiles: ReadonlyArray<ContentFile>;
  queue: ReadonlyArray<Queue>;
  gameMonitored: boolean;
  getPlatformName: (platformId: number) => string;
}

function getContentState(
  content: Content,
  contentFile: ContentFile | undefined,
  queueItem: Queue | undefined,
  gameMonitored: boolean
): ContentState {
  // The automatic search needs both flags, the one of the port plays no part
  const isMonitored = gameMonitored && content.monitored;

  if (queueItem || (content.grabbed && !content.contentFileId)) {
    return 'downloading';
  }

  if (content.contentFileId) {
    return contentFile?.cutoffNotMet && isMonitored
      ? 'toUpgrade'
      : 'downloaded';
  }

  if (!isBefore(content.releaseDate)) {
    return 'unreleased';
  }

  return isMonitored ? 'missing' : 'unmonitored';
}

export function isBaseGame({ contentNumber }: Content) {
  return contentNumber === BASE_GAME_NUMBER;
}

// One entry per port, built from its base game, with its DLC
export default function getGamePorts({
  contents,
  contentFiles,
  queue,
  gameMonitored,
  getPlatformName,
}: GetGamePortsOptions): GamePort[] {
  const gameContents = contents.map((content): GameContent => {
    const contentFile = contentFiles.find(
      ({ id }) => id === content.contentFileId
    );
    const queueItem = queue.find(
      ({ contentIds, trackedDownloadState }) =>
        contentIds?.includes(content.id) && trackedDownloadState !== 'imported'
    );

    return {
      id: content.id,
      content,
      contentFile,
      queueItem,
      state: getContentState(content, contentFile, queueItem, gameMonitored),
    };
  });

  return gameContents
    .filter(({ content }) => isBaseGame(content))
    .map((baseGame) => ({
      ...baseGame,
      platform: getPlatformName(baseGame.content.platformId),
      dlcs: orderBy(
        gameContents.filter(
          ({ content }) =>
            content.platformId === baseGame.content.platformId &&
            !isBaseGame(content)
        ),
        ['content.releaseDate', 'content.contentNumber']
      ),
    }));
}
