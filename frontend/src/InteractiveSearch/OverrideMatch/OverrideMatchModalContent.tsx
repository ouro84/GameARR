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
import ContentQuality from 'Content/ContentQuality';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Game from 'Game/Game';
import { useGame } from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import SelectContentModal from 'InteractiveImport/Content/SelectContentModal';
import { SelectedContent } from 'InteractiveImport/Content/SelectContentModalContent';
import SelectGameModal from 'InteractiveImport/Game/SelectGameModal';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectPortModal from 'InteractiveImport/Port/SelectPortModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import { ReleaseContent, useGrabRelease } from 'InteractiveSearch/useReleases';
import Language from 'Language/Language';
import formatPorts from 'Port/formatPorts';
import { QualityModel } from 'Quality/Quality';
import { useEnabledDownloadClients } from 'Settings/DownloadClients/DownloadClients/useDownloadClients';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import SelectDownloadClientModal from './DownloadClient/SelectDownloadClientModal';
import OverrideMatchData from './OverrideMatchData';
import styles from './OverrideMatchModalContent.module.css';

type SelectType =
  | 'select'
  | 'series'
  | 'season'
  | 'episode'
  | 'quality'
  | 'language'
  | 'downloadClient';

export interface OverrideMatchModalContentProps {
  indexerId: number;
  title: string;
  guid: string;
  gameId?: number;
  contents: ReleaseContent[];
  languages: Language[];
  quality: QualityModel;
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
  const [quality, setQuality] = useState(props.quality);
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
    setSelectModalOpen('series');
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
    setSelectModalOpen('season');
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
    setSelectModalOpen('episode');
  }, [setSelectModalOpen]);

  const onContentsSelect = useCallback(
    (selectedContents: SelectedContent[]) => {
      setContents(selectedContents[0].contents);
      setSelectModalOpen(null);
    },
    [setContents, setSelectModalOpen]
  );

  const onSelectQualityPress = useCallback(() => {
    setSelectModalOpen('quality');
  }, [setSelectModalOpen]);

  const onQualitySelect = useCallback(
    (quality: QualityModel) => {
      setQuality(quality);
      setSelectModalOpen(null);
    },
    [setQuality, setSelectModalOpen]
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
      setError(translate('OverrideGrabNoSeries'));
      return;
    } else if (!contents.length) {
      setError(translate('OverrideGrabNoEpisode'));
      return;
    } else if (!quality) {
      setError(translate('OverrideGrabNoQuality'));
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
        quality,
        languages,
        downloadClientId,
      },
    });
  }, [
    indexerId,
    guid,
    gameId,
    contents,
    quality,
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
            title={translate('SeriesSingular')}
            data={
              <OverrideMatchData
                value={game?.title}
                onPress={onSelectGamePress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('SeasonNumber')}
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
            title={translate('Quality')}
            data={
              <OverrideMatchData
                value={
                  <ContentQuality className={styles.label} quality={quality} />
                }
                onPress={onSelectQualityPress}
              />
            }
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
        isOpen={selectModalOpen === 'series'}
        modalTitle={modalTitle}
        onGameSelect={onGameSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectPortModal
        isOpen={selectModalOpen === 'season'}
        modalTitle={modalTitle}
        gameId={gameId}
        selectedPlatformIds={platformIds}
        onPortsSelect={onPortsSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectContentModal
        isOpen={selectModalOpen === 'episode'}
        selectedIds={[guid]}
        gameId={gameId}
        platformIds={platformIds}
        selectedDetails={title}
        modalTitle={modalTitle}
        onContentsSelect={onContentsSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectQualityModal
        isOpen={selectModalOpen === 'quality'}
        qualityId={quality ? quality.quality.id : 0}
        proper={quality ? quality.revision.version > 1 : false}
        real={quality ? quality.revision.real > 0 : false}
        modalTitle={modalTitle}
        onQualitySelect={onQualitySelect}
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
