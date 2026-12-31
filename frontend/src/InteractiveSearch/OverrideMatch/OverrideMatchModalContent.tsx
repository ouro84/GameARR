import React, { useCallback, useEffect, useMemo, useState } from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ContentLanguages from 'Content/ContentLanguages';
import ContentReleaseCriteria from 'Content/ContentReleaseCriteria';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Game from 'Game/Game';
import { useGame } from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import SelectContentModal from 'InteractiveImport/Content/SelectContentModal';
import { SelectedContent } from 'InteractiveImport/Content/SelectContentModalContent';
import SelectGameModal from 'InteractiveImport/Game/SelectGameModal';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectPortModal from 'InteractiveImport/Port/SelectPortModal';
import { ReleaseContent, useGrabRelease } from 'InteractiveSearch/useReleases';
import Language from 'Language/Language';
import formatPorts from 'Port/formatPorts';
import { useEnabledDownloadClients } from 'Settings/DownloadClients/DownloadClients/useDownloadClients';
import ReleaseCriteria from 'typings/ReleaseCriteria';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import SelectDownloadClientModal from './DownloadClient/SelectDownloadClientModal';
import OverrideMatchData from './OverrideMatchData';
import styles from './OverrideMatchModalContent.module.css';

type SelectType =
  | 'select'
  | 'game'
  | 'port'
  | 'content'
  | 'language'
  | 'downloadClient';

export interface OverrideMatchModalContentProps {
  indexerId: number;
  title: string;
  guid: string;
  gameId?: number;
  contents: ReleaseContent[];
  languages: Language[];
  criteria?: ReleaseCriteria;
  protocol: DownloadProtocol;
  isGrabbing: boolean;
  grabError?: string;
  grabRelease: ReturnType<typeof useGrabRelease>['grabRelease'];
  onModalClose(): void;
}

function OverrideMatchModalContent(props: OverrideMatchModalContentProps) {
  const modalTitle = translate('ManualGrab');
  const {
    indexerId,
    title,
    guid,
    protocol,
    criteria,
    isGrabbing,
    grabError,
    grabRelease,
    onModalClose,
  } = props;

  const [gameId, setGameId] = useState(props.gameId);
  const [platformIds, setPlatformIds] = useState(() =>
    [...new Set(props.contents.map((e) => e.platformId))].sort((a, b) => a - b)
  );
  const [contents, setContents] = useState(props.contents);
  const [languages, setLanguages] = useState(props.languages);
  const [downloadClientId, setDownloadClientId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );
  const previousIsGrabbing = usePrevious(isGrabbing);

  const game: Game | undefined = useGame(gameId);
  const { data: downloadClients } = useEnabledDownloadClients(protocol);

  const contentInfo = useMemo(() => {
    return contents.map((content) => {
      return (
        <div key={content.id}>
          {content.platformId}x{padNumber(content.contentNumber, 2)}
          {` - ${content.title}`}
        </div>
      );
    });
  }, [contents]);

  const onSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const onSelectGamePress = useCallback(() => {
    setSelectModalOpen('game');
  }, [setSelectModalOpen]);

  const onGameSelect = useCallback(
    (s: Game) => {
      setGameId(s.id);
      setPlatformIds([]);
      setContents([]);
      setSelectModalOpen(null);
    },
    [setGameId, setPlatformIds, setContents, setSelectModalOpen]
  );

  const onSelectPortPress = useCallback(() => {
    setSelectModalOpen('port');
  }, [setSelectModalOpen]);

  const onPortsSelect = useCallback(
    (s: number[]) => {
      setPlatformIds(s);
      setContents([]);
      setSelectModalOpen(null);
    },
    [setPlatformIds, setContents, setSelectModalOpen]
  );

  const onSelectContentPress = useCallback(() => {
    setSelectModalOpen('content');
  }, [setSelectModalOpen]);

  const onContentsSelect = useCallback(
    (selectedContents: SelectedContent[]) => {
      setContents(selectedContents[0].contents);
      setSelectModalOpen(null);
    },
    [setContents, setSelectModalOpen]
  );

  const onSelectLanguagesPress = useCallback(() => {
    setSelectModalOpen('language');
  }, [setSelectModalOpen]);

  const onLanguagesSelect = useCallback(
    (languages: Language[]) => {
      setLanguages(languages);
      setSelectModalOpen(null);
    },
    [setLanguages, setSelectModalOpen]
  );

  const onSelectDownloadClientPress = useCallback(() => {
    setSelectModalOpen('downloadClient');
  }, [setSelectModalOpen]);

  const onDownloadClientSelect = useCallback(
    (downloadClientId: number) => {
      setDownloadClientId(downloadClientId);
      setSelectModalOpen(null);
    },
    [setDownloadClientId, setSelectModalOpen]
  );

  const onGrabPress = useCallback(() => {
    if (!gameId) {
      setError(translate('OverrideGrabNoGame'));
      return;
    } else if (!contents.length) {
      setError(translate('OverrideGrabNoContent'));
      return;
    } else if (!languages.length) {
      setError(translate('OverrideGrabNoLanguage'));
      return;
    }

    grabRelease({
      indexerId,
      guid,
      override: {
        gameId,
        contentIds: contents.map((e) => e.id),
        languages,
        downloadClientId,
      },
    });
  }, [
    indexerId,
    guid,
    gameId,
    contents,
    languages,
    downloadClientId,
    setError,
    grabRelease,
  ]);

  useEffect(() => {
    if (!isGrabbing && previousIsGrabbing) {
      onModalClose();
    }
  }, [isGrabbing, previousIsGrabbing, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('OverrideGrabModalTitle', { title })}
      </ModalHeader>

      <ModalBody>
        <DescriptionList>
          <DescriptionListItem
            className={styles.item}
            title={translate('Game')}
            data={
              <OverrideMatchData
                value={game?.title}
                onPress={onSelectGamePress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('PortSingular')}
            data={
              <OverrideMatchData
                value={
                  platformIds.length > 1
                    ? formatPorts(platformIds)
                    : platformIds[0]
                }
                isDisabled={!game}
                onPress={onSelectPortPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Contents')}
            data={
              <OverrideMatchData
                value={contentInfo}
                isDisabled={!game || !platformIds.length}
                onPress={onSelectContentPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Criteria')}
            data={<ContentReleaseCriteria criteria={criteria} />}
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Languages')}
            data={
              <OverrideMatchData
                value={
                  <ContentLanguages
                    className={styles.label}
                    languages={languages}
                  />
                }
                onPress={onSelectLanguagesPress}
              />
            }
          />

          {downloadClients.length > 1 ? (
            <DescriptionListItem
              className={styles.item}
              title={translate('DownloadClient')}
              data={
                <OverrideMatchData
                  value={
                    downloadClients.find(
                      (downloadClient) => downloadClient.id === downloadClientId
                    )?.name ?? translate('Default')
                  }
                  onPress={onSelectDownloadClientPress}
                />
              }
            />
          ) : null}
        </DescriptionList>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.error}>{error || grabError}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <SpinnerErrorButton
            isSpinning={isGrabbing}
            error={grabError}
            onPress={onGrabPress}
          >
            {translate('GrabRelease')}
          </SpinnerErrorButton>
        </div>
      </ModalFooter>

      <SelectGameModal
        isOpen={selectModalOpen === 'game'}
        modalTitle={modalTitle}
        onGameSelect={onGameSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectPortModal
        isOpen={selectModalOpen === 'port'}
        modalTitle={modalTitle}
        gameId={gameId}
        selectedPlatformIds={platformIds}
        onPortsSelect={onPortsSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectContentModal
        isOpen={selectModalOpen === 'content'}
        selectedIds={[guid]}
        gameId={gameId}
        platformIds={platformIds}
        selectedDetails={title}
        modalTitle={modalTitle}
        onContentsSelect={onContentsSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectLanguageModal
        isOpen={selectModalOpen === 'language'}
        languageIds={languages ? languages.map((l) => l.id) : []}
        modalTitle={modalTitle}
        onLanguagesSelect={onLanguagesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectDownloadClientModal
        isOpen={selectModalOpen === 'downloadClient'}
        protocol={protocol}
        modalTitle={modalTitle}
        onDownloadClientSelect={onDownloadClientSelect}
        onModalClose={onSelectModalClose}
      />
    </ModalContent>
  );
}

export default OverrideMatchModalContent;
