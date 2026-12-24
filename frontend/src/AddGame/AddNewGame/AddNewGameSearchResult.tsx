import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import AddGame from 'AddGame/AddGame';
import { useAppDimension } from 'App/appStore';
import HeartRating from 'Components/HeartRating';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import MetadataAttribution from 'Components/MetadataAttribution';
import { Statistics } from 'Game/Game';
import GameGenres from 'Game/GameGenres';
import GamePoster from 'Game/GamePoster';
import useExistingGame from 'Game/useExistingGame';
import { icons } from 'Helpers/Props';
import { useLanguageById } from 'Language/useLanguages';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import AddNewGameModal from './AddNewGameModal';
import styles from './AddNewGameSearchResult.module.css';

function getStatusChip(status: string) {
  switch (status) {
    case 'continuing':
      return { dot: styles.chipDotAiring, label: translate('Continuing') };
    case 'upcoming':
      return { dot: styles.chipDotUpcoming, label: translate('Upcoming') };
    case 'ended':
      return { dot: styles.chipDotEnded, label: translate('Ended') };
    case 'deleted':
      return { dot: styles.chipDotFinished, label: translate('Deleted') };
    default:
      return null;
  }
}

interface AddNewGameSearchResultProps {
  game: AddGame;
}

function AddNewGameSearchResult({ game }: AddNewGameSearchResultProps) {
  const {
    tvdbId,
    title: lookupTitle,
    originalTitle,
    year,
    network,
    originalLanguage,
    genres = [],
    status,
    statistics = {} as Statistics,
    ratings,
    overview: lookupOverview,
    translations,
    images,
    isExcluded,
  } = game;

  const { preferredMetadataLanguage } = useMetadataSourceSettingsValues();
  const language = useLanguageById(preferredMetadataLanguage);
  const existingGame = useExistingGame(tvdbId);
  const isSmallScreen = useAppDimension('isSmallScreen');
  const [isNewAddGameModalOpen, setIsNewAddGameModalOpen] = useState(false);

  const portCount = statistics.portCount;
  const translation = translations.find((t) => t.language.id === language?.id);
  const title = translation?.title ?? originalTitle ?? lookupTitle;
  const overview = translation?.overview ?? lookupOverview;

  const handlePress = useCallback(() => {
    setIsNewAddGameModalOpen(true);
  }, []);

  const handleAddGameModalClose = useCallback(() => {
    setIsNewAddGameModalOpen(false);
  }, []);

  const handleTvdbLinkPress = useCallback((event: React.SyntheticEvent) => {
    event.stopPropagation();
  }, []);

  const linkProps = existingGame
    ? { to: getSeriesPath(existingGame) }
    : { onPress: handlePress };
  let ports = translate('OneSeason');

  if (portCount > 1) {
    ports = translate('CountSeasons', { count: portCount });
  }

  const statusChip = getStatusChip(status);

  return (
    <div
      className={classNames(
        styles.searchResult,
        isExcluded && styles.searchResultExcluded
      )}
    >
      <Link
        className={styles.underlay}
        aria-label={
          existingGame ? title : translate('AddSeriesWithTitle', { title })
        }
        {...linkProps}
      />

      <div className={styles.overlay}>
        {isSmallScreen ? null : (
          <GamePoster
            className={styles.poster}
            images={images}
            size={250}
            overflow={true}
            lazy={false}
            title={title}
          />
        )}

        <div className={styles.content}>
          <div className={styles.titleRow}>
            <div className={styles.titleContainer}>
              <div className={styles.title}>
                {title}

                {!title.includes(String(year)) && year ? (
                  <span className={styles.year}>({year})</span>
                ) : null}
              </div>
            </div>

            <div className={styles.icons}>
              {existingGame ? (
                <Icon
                  className={styles.alreadyExistsIcon}
                  name={icons.CHECK_CIRCLE}
                  size={24}
                  title={translate('AlreadyInYourLibrary')}
                />
              ) : null}

              {isExcluded ? (
                <Icon
                  className={styles.excludedIcon}
                  name={icons.DANGER}
                  size={24}
                  title={translate('SeriesInImportListExclusions')}
                />
              ) : null}

              <Link
                className={styles.tvdbLink}
                to={`https://www.thetvdb.com/?tab=series&id=${tvdbId}`}
                aria-label={translate('ViewSeriesOnTvdb', { title })}
                onPress={handleTvdbLinkPress}
              >
                <Icon name={icons.EXTERNAL_LINK} size={16} aria-hidden={true} />
              </Link>
            </div>
          </div>

          <div className={styles.chips}>
            {ratings.votes > 0 ? (
              <span className={styles.chip}>
                <HeartRating
                  rating={ratings.value}
                  votes={ratings.votes}
                  iconSize={11}
                />
              </span>
            ) : null}

            {statusChip ? (
              <span className={styles.chip}>
                <span className={classNames(styles.chipDot, statusChip.dot)} />
                {statusChip.label}
              </span>
            ) : null}

            {network ? <span className={styles.chip}>{network}</span> : null}

            {originalLanguage?.name ? (
              <span className={styles.chip}>{originalLanguage.name}</span>
            ) : null}

            {genres.length > 0 ? (
              <span className={styles.chip}>
                <GameGenres className={styles.genres} genres={genres} />
              </span>
            ) : null}

            {portCount ? <span className={styles.chip}>{ports}</span> : null}
          </div>

          <div className={styles.overview}>{overview}</div>

          <MetadataAttribution />
        </div>
      </div>

      <AddNewGameModal
        isOpen={isNewAddGameModalOpen && !existingGame}
        game={game}
        onModalClose={handleAddGameModalClose}
      />
    </div>
  );
}

export default AddNewGameSearchResult;
