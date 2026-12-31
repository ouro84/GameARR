import React from 'react';
import FieldSet from 'Components/FieldSet';
import ContentFormats from 'Content/ContentFormats';
import GameTitleLink from 'Game/GameTitleLink';
import getRegionName from 'Region/getRegionName';
import translate from 'Utilities/String/translate';
import { ContentType, ParseModel } from './ParseModel';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultProps {
  item: ParseModel;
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
    criteria,
    version,
    contents: contentTypes,
    quality,
  } = parsedContentInfo;

  const languageNames = (languages ?? criteria.languages).map((l) => l.name);

  if (criteria.isMultiLanguage) {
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
          data={criteria.regions.map(getRegionName).join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('Languages')}
          data={languageNames.join(', ') || '-'}
        />

        <ParseResultItem
          title={translate('Formats')}
          data={criteria.formats.join(', ') || '-'}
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
