import React, { useEffect, useMemo, useRef } from 'react';
import { SelectProvider } from 'App/Select/SelectContext';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import useGames from 'Game/useGames';
import { kinds } from 'Helpers/Props';
import { Platform } from 'Platform/usePlatforms';
import translate from 'Utilities/String/translate';
import useLibraryFolder from '../useLibraryFolder';
import { getImportGameEligibility } from './importGameEligibility';
import ImportGameFooter from './ImportGameFooter';
import ImportGameList from './ImportGameList';
import {
  clearImportGames,
  setImportGameElements,
  useImportGameItems,
  useImportGameResults,
} from './importGameStore';
import useLibraryImport from './useLibraryImport';
import useProcessLookupQueue from './useProcessLookupQueue';
import styles from './ImportGameContent.module.css';

interface ImportGameContentProps {
  platform: Platform;
}

function ImportGameContent({ platform }: ImportGameContentProps) {
  const { id: platformId, name: platformName } = platform;

  const scrollerRef = useRef<HTMLDivElement>(null);

  const { elements, unusableReason, error, isFetched, refetch } =
    useLibraryFolder(platformId);
  const { data: games } = useGames();
  const { importGames, importingIds, isImporting, importError } =
    useLibraryImport(platformId, refetch);

  const ids = useMemo(() => elements.map(({ name }) => name), [elements]);
  const selectItems = useMemo(() => ids.map((id) => ({ id })), [ids]);
  const items = useImportGameItems(ids);
  const results = useImportGameResults();

  useProcessLookupQueue(platformId);

  useEffect(() => {
    return () => {
      clearImportGames();
    };
  }, []);

  useEffect(() => {
    if (isFetched) {
      setImportGameElements(elements, games);
    }
  }, [elements, games, isFetched]);

  const eligibility = useMemo(
    () =>
      getImportGameEligibility({
        items,
        platformId,
        games,
        importingIds,
        results,
      }),
    [items, platformId, games, importingIds, results]
  );

  const isPopulated = isFetched && !error;

  return (
    <SelectProvider items={selectItems}>
      <PageContent title={`${translate('ImportGames')} - ${platformName}`}>
        <PageContentBody ref={scrollerRef}>
          <div className={styles.content}>
            <PageHeading
              scope={translate('ImportGames')}
              title={platformName}
            />

            {isFetched ? null : <LoadingIndicator />}

            {isFetched && error ? (
              <Alert kind={kinds.DANGER}>
                {translate('PlatformFolderLoadError')}
              </Alert>
            ) : null}

            {isPopulated && unusableReason ? (
              <Alert kind={kinds.WARNING}>{unusableReason}</Alert>
            ) : null}

            {isPopulated && !unusableReason && !elements.length ? (
              <Alert kind={kinds.INFO}>
                {translate('PlatformFolderNothingToImport', { platformName })}
              </Alert>
            ) : null}

            {isPopulated && elements.length && scrollerRef.current ? (
              <ImportGameList
                items={items}
                eligibility={eligibility}
                results={results}
                scrollerRef={scrollerRef}
              />
            ) : null}
          </div>
        </PageContentBody>

        {isPopulated && elements.length ? (
          <ImportGameFooter
            items={items}
            eligibility={eligibility}
            results={results}
            isImporting={isImporting}
            importError={importError}
            onImportPress={importGames}
          />
        ) : null}
      </PageContent>
    </SelectProvider>
  );
}

export default ImportGameContent;
