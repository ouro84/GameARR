import React from 'react';
import FieldSet from 'Components/FieldSet';
import ContentFormats from 'Content/ContentFormats';
import GameTitleLink from 'Game/GameTitleLink';
import translate from 'Utilities/String/translate';
import { ContentType, ParseModel, Region } from './ParseModel';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultProps {
  item: ParseModel;
}

function getRegionName(region: Region) {
  switch (region) {
    case 'europe':
      return translate('RegionEurope');
    case 'usa':
      return translate('RegionUsa');
    case 'japan':
      return translate('RegionJapan');
    case 'world':
      return translate('RegionWorld');
    case 'france':
      return translate('RegionFrance');
    case 'germany':
      return translate('RegionGermany');
    case 'spain':
      return translate('RegionSpain');
    case 'italy':
      return translate('RegionItaly');
    case 'unitedKingdom':
      return translate('RegionUnitedKingdom');
    case 'australia':
      return translate('RegionAustralia');
    case 'korea':
      return translate('RegionKorea');
    case 'china':
      return translate('RegionChina');
    case 'brazil':
      return translate('RegionBrazil');
    default:
      return translate('Unknown');
  }
}

function getContentTypeName(contentType: ContentType) {
  switch (contentType) {
    case 'baseGame':
      return translate('BaseGame');
    case 'update':
      return translate('GameUpdate');
    case 'dlc':
      return translate('Dlc');
    default:
      return translate('Unknown');
  }
}

function ParseResult(props: ParseResultProps) {
  const { item } = props;
  const {
    customFormats,
    customFormatScore,
    contents,
    languages,
    parsedContentInfo,
    platformName,
    game,
  } = item;

  const {
    releaseTitle,
    gameTitle,
    releaseGroup,
    regions,
    isMultiLanguage,
    formats,
    version,
    contents: contentTypes,
    quality,
  } = parsedContentInfo;

  const languageNames = (languages ?? parsedContentInfo.languages).map(
    (l) => l.name
  );

  if (isMultiLanguage) {
    languageNames.push(translate('MultiLanguages'));
  }

  return (
    <div>
      <FieldSet legend={translate('Release')}>
        <ParseResultItem
          title={translate('ReleaseTitle')}
          data={releaseTitle}
        />

        <ParseResultItem title={translate('GameTitle')} data={gameTitle} />

        <ParseResultItem
          title={translate('Platform')}
          data={platformName ?? '-'}
        />

        <ParseResultItem
          title={translate('Regions')}
          data={regions.map(getRegionName).join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('Languages')}
          data={languageNames.join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('Formats')}
          data={formats.join(', ') || '-'}
        />

        <ParseResultItem title={translate('Version')} data={version ?? '-'} />

        <ParseResultItem
          title={translate('Contents')}
          data={contentTypes.map(getContentTypeName).join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('ReleaseGroup')}
          data={releaseGroup ?? '-'}
        />
      </FieldSet>

      <FieldSet legend={translate('Quality')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={translate('Quality')}
              data={quality.quality.name}
            />
            <ParseResultItem
              title={translate('Proper')}
              data={
                quality.revision.version > 1 && !quality.revision.isRepack
                  ? translate('True')
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('Repack')}
              data={quality.revision.isRepack ? translate('True') : '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('Version')}
              data={
                quality.revision.version > 1 ? quality.revision.version : '-'
              }
            />

            <ParseResultItem
              title={translate('Real')}
              data={quality.revision.real ? translate('True') : '-'}
            />
          </div>
        </div>
      </FieldSet>

      <FieldSet legend={translate('Details')}>
        <ParseResultItem
          title={translate('MatchedToGame')}
          data={
            game ? (
              <GameTitleLink
                gameId={game.id}
                titleSlug={game.titleSlug}
                title={game.title}
              />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('MatchedToPort')}
          data={contents.length ? platformName : '-'}
        />

        <ParseResultItem
          title={translate('MatchedToContent')}
          data={contents.map((c) => c.title).join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('CustomFormats')}
          data={
            customFormats?.length ? (
              <ContentFormats formats={customFormats} />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormatScore')}
          data={customFormatScore}
        />
      </FieldSet>
    </div>
  );
}

export default ParseResult;
