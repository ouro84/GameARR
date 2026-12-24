import classNames from 'classnames';
import React, { useCallback, useMemo, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CheckInput from 'Components/Form/CheckInput';
import EnhancedSelectInput, {
  EnhancedSelectInputValue,
} from 'Components/Form/Select/EnhancedSelectInput';
import LanguageSelectInput from 'Components/Form/Select/LanguageSelectInput';
import MonitorEpisodesSelectInput from 'Components/Form/Select/MonitorEpisodesSelectInput';
import QualityProfileSelectInput from 'Components/Form/Select/QualityProfileSelectInput';
import Label from 'Components/Label';
import GamePoster from 'Game/GamePoster';
import { kinds } from 'Helpers/Props';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import { ImportGameEligibility } from './importGameEligibility';
import {
  ImportGameItem,
  UnamppedFolderItem,
  updateImportGameItem,
  useImportGameItem,
} from './importGameStore';
import ImportGameSelectGame from './SelectGame/ImportGameSelectGame';
import styles from './ImportGameCard.module.css';

function getMatchStatusLabel(eligibility: ImportGameEligibility) {
  switch (eligibility) {
    case 'existing':
      return translate('AlreadyInLibrary');
    case 'duplicate':
      return translate('DuplicateMatch');
    case 'unmatched':
      return translate('Pending');
    case 'ready':
    default:
      return null;
  }
}

interface ImportGameCardProps {
  unmappedFolder: UnamppedFolderItem;
  duplicateIds: string[];
  eligibility: ImportGameEligibility;
  isCompact: boolean;
  isStacked: boolean;
}

function ImportGameCard({
  unmappedFolder,
  duplicateIds,
  eligibility,
  isCompact,
  isStacked,
}: ImportGameCardProps) {
  const id = unmappedFolder.id;

  const item = useImportGameItem(unmappedFolder.id);

  const {
    relativePath,
    language,
    monitor,
    qualityProfileId,
    seasonFolder,
    selectedGame,
  } = item ?? {};

  const { setItemStates, toggleSelected, useIsSelected } =
    useSelect<ImportGameItem>();
  const isSelected = useIsSelected(id);
  const isBlocked = eligibility === 'unmatched' || eligibility === 'existing';
  const needsAttention =
    isBlocked || (eligibility === 'duplicate' && !isSelected);
  const matchStatusLabel = getMatchStatusLabel(eligibility);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      updateImportGameItem({ id, [name]: value });
    },
    [id]
  );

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

  const [isSearching, setIsSearching] = useState(false);

  const portFolderOptions: EnhancedSelectInputValue<boolean>[] = useMemo(
    () => [
      { key: true, value: translate('Yes') },
      { key: false, value: translate('No') },
    ],
    []
  );

  return (
    <div
      className={classNames(
        styles.rowLayout,
        isCompact && styles.compact,
        isStacked && styles.stacked,
        needsAttention && styles.needsAttention,
        selectedGame && styles.matched,
        isSearching && styles.searching
      )}
    >
      <CheckInput
        className={styles.selectInput}
        containerClassName={styles.selectContainer}
        name={id}
        ariaLabel={translate('SelectRow')}
        value={isSelected}
        isDisabled={isBlocked}
        onChange={handleSelectedChange}
      />

      <div className={styles.poster}>
        {selectedGame ? (
          <GamePoster
            title={selectedGame.title}
            images={selectedGame.images}
            size={250}
            lazy={false}
            overflow={true}
          />
        ) : (
          <div className={styles.posterPlaceholder}>?</div>
        )}
      </div>

      <div
        className={classNames(
          styles.gameInfo,
          needsAttention && styles.attentionInfo
        )}
      >
        <div className={styles.identity}>
          {selectedGame ? (
            <>
              <div className={styles.titleRow}>
                <ImportGameSelectGame
                  id={id}
                  onEditingChange={setIsSearching}
                />
              </div>

              <div className={styles.source}>
                <span className={styles.folder}>{relativePath}</span>
                {selectedGame.network ? ` · ${selectedGame.network}` : null}
              </div>
            </>
          ) : (
            <>
              <div className={styles.folderName}>{relativePath}</div>
              <div className={styles.source}>
                <span className={styles.folder}>{unmappedFolder.path}</span>
              </div>
            </>
          )}
        </div>

        {needsAttention && matchStatusLabel ? (
          <>
            <Label
              className={classNames(
                styles.matchStatus,
                !selectedGame && styles.matchStatusStackedHidden
              )}
              kind={kinds.WARNING}
            >
              {matchStatusLabel}
            </Label>

            {selectedGame ? null : (
              <div className={styles.matchAction}>
                <ImportGameSelectGame
                  id={id}
                  onEditingChange={setIsSearching}
                />
              </div>
            )}
          </>
        ) : (
          <div className={styles.settingsRow}>
            <div className={styles.setting}>
              <div className={styles.settingLabel}>{translate('Monitor')}</div>

              <MonitorEpisodesSelectInput
                name="monitor"
                value={monitor}
                modalTitle={translate('Monitor')}
                isDisabled={!selectedGame}
                onChange={handleInputChange}
              />
            </div>

            <div className={styles.setting}>
              <div className={styles.settingLabel}>
                {translate('QualityProfile')}
              </div>

              <QualityProfileSelectInput
                name="qualityProfileId"
                value={qualityProfileId}
                modalTitle={translate('QualityProfile')}
                isDisabled={!selectedGame}
                onChange={handleInputChange}
              />
            </div>

            <div className={styles.setting}>
              <div className={styles.settingLabel}>
                {translate('MetadataLanguage')}
              </div>

              <LanguageSelectInput
                name="language"
                value={language}
                modalTitle={translate('MetadataLanguage')}
                isDisabled={!selectedGame}
                includeAny={false}
                onChange={handleInputChange}
              />
            </div>

            <div className={styles.setting}>
              <div className={styles.settingLabel}>
                {translate('SeasonFolder')}
              </div>

              <EnhancedSelectInput
                name="seasonFolder"
                value={seasonFolder}
                modalTitle={translate('SeasonFolder')}
                values={portFolderOptions}
                isDisabled={!selectedGame}
                onChange={handleInputChange}
              />
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default ImportGameCard;
