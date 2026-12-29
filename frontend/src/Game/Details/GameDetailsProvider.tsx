import React, { PropsWithChildren } from 'react';
import QueueDetailsProvider from 'Activity/Queue/Details/QueueDetailsProvider';
import { ContentFileContext } from 'ContentFile/ContentFileProvider';
import useContentFiles from 'ContentFile/useContentFiles';

function GameDetailsProvider({
  gameId,
  children,
}: PropsWithChildren<{ gameId: number }>) {
  const { data } = useContentFiles({ gameId });

  return (
    <QueueDetailsProvider gameId={gameId}>
      <ContentFileContext.Provider value={data}>
        {children}
      </ContentFileContext.Provider>
    </QueueDetailsProvider>
  );
}

export default GameDetailsProvider;
