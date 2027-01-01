import classNames from 'classnames';
import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CheckInput from 'Components/Form/CheckInput';
import Label, { LabelProps } from 'Components/Label';
import GamePoster from 'Game/GamePoster';
import { kinds } from 'Helpers/Props';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import { ImportGameEligibility } from './importGameEligibility';
import { ImportGameItem } from './importGameStore';
import ImportGameSelectGame from './SelectGame/ImportGameSelectGame';
import styles from './ImportGameCard.module.css';

interface Status {
  kind: LabelProps['kind'];
  label: string;
}

function getStatus(
  eligibility: ImportGameEligibility,
  hasFailed: boolean,
  hasSearched: boolean,
  isSelected: boolean
): Status | null {
  if (eligibility === 'imported') {
    return { kind: kinds.SUCCESS, label: translate('Imported') };
  }

  if (eligibility === 'importing') {
    return { kind: kinds.INFO, label: translate('Importing') };
  }

  if (eligibility === 'existing') {
    return { kind: kinds.WARNING, label: translate('AlreadyHasFile') };
  }

  if (hasFailed) {
    return { kind: kinds.DANGER, label: translate('Failed') };
  }

  if (eligibility === 'unmatched') {
    return {
      kind: kinds.WARNING,
      label: translate(hasSearched ? 'NoMatchFound' : 'Pending'),
    };
  }

  if (eligibility === 'duplicate' && !isSelected) {
    return { kind: kinds.WARNING, label: translate('DuplicateMatch') };
  }

  return null;
}

interface ImportGameCardProps {
  item: ImportGameItem;
  duplicateIds: string[];
  eligibility: ImportGameEligibility;
  failureReason?: string;
  isCompact: boolean;
  isStacked: boolean;
}

function ImportGameCard({
  item,
  duplicateIds,
  eligibility,
  failureReason,
  isCompact,
  isStacked,
}: ImportGameCardProps) {
  const { id, element, selectedGame, hasSearched, isEditing } = item;
  const { name, isFolder, size } = element;

  const { setItemStates, toggleSelected, useIsSelected } =
    useSelect<ImportGameItem>();
  const isSelected = useIsSelected(id);

  const isSelectable = eligibility === 'ready' || eligibility === 'duplicate';
  const canChangeGame =
    eligibility !== 'importing' && eligibility !== 'imported';

  const status = getStatus(
    eligibility,
    !!failureReason,
    hasSearched,
    isSelected
  );

  const details = [
    translate(isFolder ? 'Folder' : 'File'),
    size == null ? null : formatBytes(size),
    selectedGame?.publisher,
  ].filter(Boolean);

  const handleSelectedChange = useCallback(
    ({ value, shiftKey }: CheckInputChanged) => {
      if (eligibility === 'duplicate') {
        setItemStates(
          value
            ? duplicateIds.map((duplicateId) => ({
                id: duplicateId,
                isSelected: duplicateId === id,
              }))
            : [{ id, isSelected: false }]
        );

        return;
      }

      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [id, duplicateIds, eligibility, setItemStates, toggleSelected]
  );

  return (
    <div
      className={classNames(
        styles.rowLayout,
        isCompact && styles.compact,
        isStacked && styles.stacked,
        failureReason && styles.failed,
        selectedGame && styles.matched,
        isEditing && styles.searching
      )}
    >
      <CheckInput
        className={styles.selectInput}
        containerClassName={styles.selectContainer}
        name={id}
        ariaLabel={`${translate('SelectRow')}: ${name}`}
        value={isSelected}
        isDisabled={!isSelectable}
        onChange={handleSelectedChange}
      />

      <div className={styles.poster}>
        {selectedGame ? (
          <GamePoster
            title={selectedGame.title}
            images={selectedGame.images}
            lazy={false}
            overflow={true}
          />
        ) : (
          <div className={styles.posterPlaceholder}>?</div>
        )}
      </div>

      <div className={styles.gameInfo}>
        <div className={styles.identity}>
          {selectedGame && canChangeGame ? (
            <div className={styles.titleRow}>
              <ImportGameSelectGame item={item} />
            </div>
          ) : (
            <div className={styles.title}>{selectedGame?.title ?? name}</div>
          )}

          <div className={styles.source} title={name}>
            {selectedGame ? (
              <>
                <span className={styles.element}>{name}</span>
                {' · '}
              </>
            ) : null}
            {details.join(' · ')}
          </div>
        </div>

        {status ? (
          <Label
            className={classNames(
              styles.matchStatus,
              eligibility === 'unmatched' && styles.matchStatusStackedHidden
            )}
            kind={status.kind}
          >
            {status.label}
          </Label>
        ) : null}

        {!selectedGame && canChangeGame ? (
          <div className={styles.matchAction}>
            <ImportGameSelectGame item={item} />
          </div>
        ) : null}

        {failureReason ? (
          <div className={styles.failureReason} title={failureReason}>
            {failureReason}
          </div>
        ) : null}
      </div>
    </div>
  );
}

export default ImportGameCard;
