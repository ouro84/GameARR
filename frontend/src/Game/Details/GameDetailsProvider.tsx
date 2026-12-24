import React, { PropsWithChildren } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { EpisodeFileContext } from 'EpisodeFile/EpisodeFileProvider';
import useEpisodeFiles from 'EpisodeFile/useEpisodeFiles';

function GameDetailsProvider({
  gameId,
  children,
}: PropsWithChildren<{ gameId: number }>) {
  const { data } = useEpisodeFiles({ gameId });

  return (
    <QueueDetailsProvider gameId={gameId}>
      <EpisodeFileContext.Provider value={data}>
        {children}
      </EpisodeFileContext.Provider>
    </QueueDetailsProvider>
  );
}

export default GameDetailsProvider;
