import React, { useCallback, useMemo, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Alert from 'Components/Alert';
import CheckInput from 'Components/Form/CheckInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import PageContentFooter from 'Components/Page/PageContentFooter';
import { icons, kinds } from 'Helpers/Props';
import MetadataSettingsModal from 'Settings/MetadataSource/MetadataSettingsModal';
import { CheckInputChanged } from 'typings/inputs';
import { ApiError } from 'Utilities/Fetch/fetchJson';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import {
  getFailureReason,
  getImportGameSelection,
  ImportGameEligibilityResult,
} from './importGameEligibility';
import {
  ImportGameItem,
  ImportGameResult,
  setImportGameViewOption,
  startProcessing,
  stopProcessing,
  useImportGameViewOption,
  useLookupError,
  useLookupQueueHasItems,
} from './importGameStore';
import styles from './ImportGameFooter.module.css';

interface ImportGameFooterProps {
  items: ImportGameItem[];
  eligibility: ImportGameEligibilityResult;
  results: Record<string, ImportGameResult>;
  isImporting: boolean;
  importError: ApiError | null;
  onImportPress: (ids: string[]) => void;
}

function ImportGameFooter({
  items,
  eligibility,
  results,
  isImporting,
  importError,
  onImportPress,
}: ImportGameFooterProps) {
  const compactRows = useImportGameViewOption('compactRows');
  const isLookingUpGames = useLookupQueueHasItems();
  const lookupError = useLookupError();

  const { setItemStates, unselectAll, useSelectedIds } =
    useSelect<ImportGameItem>();
  const selectedIds = useSelectedIds();

  const { importableIds } = useMemo(
    () => getImportGameSelection(eligibility, selectedIds),
    [eligibility, selectedIds]
  );

  const selectableCount = useMemo(() => {
    let count = eligibility.duplicateIdsByIgdbId.size;

    eligibility.eligibilityById.forEach((status) => {
      if (status === 'ready') {
        count++;
      }
    });

    return count;
  }, [eligibility]);

  const {
    existingCount,
    failedCount,
    importedCount,
    importingCount,
    pendingCount,
    readyCount,
    unsearchedCount,
  } = useMemo(() => {
    const importableIdSet = new Set(importableIds);
    const counts = {
      existingCount: 0,
      failedCount: 0,
      importedCount: 0,
      importingCount: 0,
      pendingCount: 0,
      readyCount: 0,
      unsearchedCount: 0,
    };

    items.forEach((item) => {
      const status = eligibility.eligibilityById.get(item.id);

      if (!item.hasSearched) {
        counts.unsearchedCount++;
      }

      if (status === 'imported') {
        counts.importedCount++;
      } else if (status === 'importing') {
        counts.importingCount++;
      } else if (status === 'existing') {
        counts.existingCount++;
      } else if (getFailureReason(item, results[item.id])) {
        counts.failedCount++;
      } else if (status === 'ready' || importableIdSet.has(item.id)) {
        counts.readyCount++;
      } else {
        counts.pendingCount++;
      }
    });

    return counts;
  }, [items, eligibility, results, importableIds]);

  const selectAllValue = useMemo(() => {
    if (importableIds.length > 0 && importableIds.length === selectableCount) {
      return true;
    }

    if (importableIds.length === 0) {
      return false;
    }

    return null;
  }, [selectableCount, importableIds]);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        const selectedIdSet = new Set(selectedIds);
        const duplicateChoiceIds = new Set<string>();

        eligibility.duplicateIdsByIgdbId.forEach((ids) => {
          duplicateChoiceIds.add(
            ids.find((id) => selectedIdSet.has(id)) ?? ids[0]
          );
        });

        setItemStates(
          items.map((item) => {
            const status = eligibility.eligibilityById.get(item.id);

            return {
              id: item.id,
              isSelected: status === 'ready' || duplicateChoiceIds.has(item.id),
            };
          })
        );
      } else {
        unselectAll();
      }
    },
    [eligibility, items, selectedIds, setItemStates, unselectAll]
  );

  const handleCompactRowsChange = useCallback(
    ({ value }: CheckInputChanged) => {
      setImportGameViewOption('compactRows', value);
    },
    []
  );

  const handleCancelLookupPress = useCallback(() => {
    stopProcessing();
  }, []);

  const handleImportPress = useCallback(() => {
    onImportPress(importableIds);
  }, [onImportPress, importableIds]);

  const [isMetadataSettingsModalOpen, setIsMetadataSettingsModalOpen] =
    useState(false);

  const handleMetadataSettingsPress = useCallback(() => {
    setIsMetadataSettingsModalOpen(true);
  }, []);

  const handleMetadataSettingsModalClose = useCallback(() => {
    setIsMetadataSettingsModalOpen(false);
  }, []);

  const errorMessage = importError
    ? getErrorMessage(importError) || importError.message
    : lookupError;

  return (
    <PageContentFooter className={styles.footerShell}>
      <div className={styles.footerContent}>
        {errorMessage ? (
          <Alert className={styles.error} kind={kinds.DANGER}>
            {errorMessage}
          </Alert>
        ) : null}

        <div className={styles.footerRow}>
          <div className={styles.selectionGroup}>
            <CheckInput
              className={styles.selectAllInput}
              containerClassName={styles.selectAllContainer}
              name="selectAllRows"
              ariaLabel={translate('SelectAll')}
              value={selectAllValue}
              onChange={handleSelectAllChange}
            />

            <span className={styles.selectionLabel}>
              {translate('CountOfTotalSelected', {
                selectedCount: importableIds.length,
                totalCount: items.length,
              })}
            </span>
          </div>

          <div className={styles.queueStatus}>
            <span className={styles.statusItem}>
              <span className={styles.readyDot} />
              <strong>{translate('CountReady', { count: readyCount })}</strong>
            </span>

            {pendingCount ? (
              <span className={styles.statusItem}>
                <span className={styles.attentionDot} />
                {translate('CountPending', { count: pendingCount })}
              </span>
            ) : null}

            {existingCount ? (
              <span className={styles.statusItem}>
                <span className={styles.existingDot} />
                {translate('CountAlreadyHaveFile', { count: existingCount })}
              </span>
            ) : null}

            {importedCount ? (
              <span className={styles.statusItem}>
                <span className={styles.readyDot} />
                {translate('CountImported', { count: importedCount })}
              </span>
            ) : null}

            {failedCount ? (
              <span className={styles.statusItem}>
                <span className={styles.failedDot} />
                {translate('CountFailed', { count: failedCount })}
              </span>
            ) : null}
          </div>

          <div className={styles.compactToggle}>
            <CheckInput
              className={styles.selectAllInput}
              containerClassName={styles.selectAllContainer}
              name="compactRows"
              ariaLabel={translate('CompactRows')}
              value={compactRows}
              onChange={handleCompactRowsChange}
            />

            <span className={styles.selectionLabel}>
              {translate('CompactRows')}
            </span>
          </div>

          <div className={styles.buttonGroup}>
            <Button kind={kinds.DEFAULT} onPress={handleMetadataSettingsPress}>
              {translate('MetadataSettings')}
            </Button>

            <div className={styles.importButtonContainer}>
              <SpinnerButton
                className={styles.importButton}
                kind={kinds.DEFAULT}
                isSpinning={isImporting}
                isDisabled={!importableIds.length || isLookingUpGames}
                onPress={handleImportPress}
              >
                {translate('ImportCountGames', {
                  selectedCount: importingCount || importableIds.length,
                })}
              </SpinnerButton>

              {isLookingUpGames ? (
                <Button
                  className={styles.stopButton}
                  kind={kinds.PRIMARY}
                  onPress={handleCancelLookupPress}
                >
                  <Icon name={icons.SPINNER} isSpinning={true} size={14} />

                  {translate('Stop')}
                </Button>
              ) : null}

              {unsearchedCount && !isLookingUpGames ? (
                <Button
                  className={styles.loadingButton}
                  kind={kinds.PRIMARY}
                  onPress={startProcessing}
                >
                  {translate('FindCountGames', { count: unsearchedCount })}
                </Button>
              ) : null}
            </div>
          </div>
        </div>
      </div>

      <MetadataSettingsModal
        isOpen={isMetadataSettingsModalOpen}
        onModalClose={handleMetadataSettingsModalClose}
      />
    </PageContentFooter>
  );
}

export default ImportGameFooter;
