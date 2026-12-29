import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import { ContentFile } from './ContentFile';
import useContentFiles, { ContentFileFilter } from './useContentFiles';

export const ContentFileContext = createContext<
  ReadonlyArray<ContentFile> | undefined
>(undefined);

export default function ContentFileProvider({
  children,
  ...filter
}: PropsWithChildren<ContentFileFilter>) {
  const { data } = useContentFiles(filter);

  return (
    <ContentFileContext.Provider value={data}>
      {children}
    </ContentFileContext.Provider>
  );
}

function useContentFileFromContext(id: number | undefined) {
  const contentFiles = useContext(ContentFileContext);

  return useMemo(() => {
    if (id === undefined) {
      return undefined;
    }

    return contentFiles?.find((item) => item.id === id);
  }, [id, contentFiles]);
}

export function useContentFile(id: number | undefined) {
  const hasContentFileContext = !!useContext(ContentFileContext);
  const contextContentFile = useContentFileFromContext(id);

  const { data } = useContentFiles({
    contentFileIds: id && !hasContentFileContext ? [id] : [],
  });

  return contextContentFile ?? data.find((item) => item.id === id);
}

export interface GameContentFile {
  count: number;
  contentsWithFiles: number;
}
