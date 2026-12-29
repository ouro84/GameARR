import React from 'react';
import EpisodeLanguages from 'Content/ContentLanguages';
import { useEpisodeFile } from './ContentFileProvider';

interface EpisodeFileLanguagesProps {
  episodeFileId: number | undefined;
}

function EpisodeFileLanguages({ episodeFileId }: EpisodeFileLanguagesProps) {
  const episodeFile = useEpisodeFile(episodeFileId);

  return <EpisodeLanguages languages={episodeFile?.languages ?? []} />;
}

export default EpisodeFileLanguages;
