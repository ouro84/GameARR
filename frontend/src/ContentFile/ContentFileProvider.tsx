import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import { EpisodeFile } from './ContentFile';
import useEpisodeFiles, { EpisodeFileFilter } from './useContentFiles';

export const EpisodeFileContext = createContext<
  ReadonlyArray<EpisodeFile> | undefined
>(undefined);

export default function EpisodeFileProvider({
  children,
  ...filter
}: PropsWithChildren<EpisodeFileFilter>) {
  const { data } = useEpisodeFiles(filter);

  return (
    <EpisodeFileContext.Provider value={data}>
      {children}
    </EpisodeFileContext.Provider>
  );
}

function useEpisodeFileFromContext(id: number | undefined) {
  const episodeFiles = useContext(EpisodeFileContext);

  return useMemo(() => {
    if (id === undefined) {
      return undefined;
    }

    return episodeFiles?.find((item) => item.id === id);
  }, [id, episodeFiles]);
}

export function useEpisodeFile(id: number | undefined) {
  const hasEpisodeFileContext = !!useContext(EpisodeFileContext);
  const contextEpisodeFile = useEpisodeFileFromContext(id);

  const { data } = useEpisodeFiles({
    contentFileIds: id && !hasEpisodeFileContext ? [id] : [],
  });

  return contextEpisodeFile ?? data.find((item) => item.id === id);
}

export interface SeriesEpisodeFile {
  count: number;
  episodesWithFiles: number;
}
