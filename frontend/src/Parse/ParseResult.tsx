import React from 'react';
import FieldSet from 'Components/FieldSet';
import EpisodeFormats from 'Episode/EpisodeFormats';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import { ParseModel } from './ParseModel';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultProps {
  item: ParseModel;
}

function ParseResult(props: ParseResultProps) {
  const { item } = props;
  const {
    customFormats,
    customFormatScore,
    contents,
    languages,
    parsedContentInfo,
    game,
  } = item;

  const {
    releaseTitle,
    gameTitle,
    gameTitleInfo,
    releaseGroup,
    releaseHash,
    platformIds = [],
    contentNumbers,
    fullPort,
    isMultiPort,
    isPartialPort,
    quality,
  } = parsedContentInfo;

  const finalLanguages = languages ?? parsedContentInfo.languages;

  return (
    <div>
      <FieldSet legend={translate('Release')}>
        <ParseResultItem
          title={translate('ReleaseTitle')}
          data={releaseTitle}
        />

        <ParseResultItem title={translate('SeriesTitle')} data={gameTitle} />

        <ParseResultItem
          title={translate('Year')}
          data={gameTitleInfo.year > 0 ? gameTitleInfo.year : '-'}
        />

        <ParseResultItem
          title={translate('AllTitles')}
          data={
            gameTitleInfo.allTitles?.length > 0
              ? gameTitleInfo.allTitles.join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('ReleaseGroup')}
          data={releaseGroup ?? '-'}
        />

        <ParseResultItem
          title={translate('ReleaseHash')}
          data={releaseHash ? releaseHash : '-'}
        />
      </FieldSet>

      <FieldSet legend={translate('EpisodeInfo')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={
                platformIds.length > 1
                  ? translate('SeasonNumbers')
                  : translate('SeasonNumber')
              }
              data={platformIds.length === 0 ? '-' : platformIds.join(', ')}
            />

            <ParseResultItem
              title={translate('EpisodeNumbers')}
              data={contentNumbers.join(', ') || '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('FullSeason')}
              data={fullPort ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('MultiSeason')}
              data={isMultiPort ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('PartialSeason')}
              data={isPartialPort ? translate('True') : translate('False')}
            />
          </div>
        </div>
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

      <FieldSet legend={translate('Languages')}>
        <ParseResultItem
          title={translate('Languages')}
          data={finalLanguages.map((l) => l.name).join(', ')}
        />
      </FieldSet>

      <FieldSet legend={translate('Details')}>
        <ParseResultItem
          title={translate('MatchedToSeries')}
          data={
            game ? (
              <SeriesTitleLink
                seriesId={game.id}
                titleSlug={game.titleSlug}
                title={game.title}
              />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('MatchedToSeason')}
          data={
            contents.length
              ? [...new Set(contents.map((e) => e.platformId))].join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('MatchedToEpisodes')}
          data={
            contents.length ? (
              <div>
                {contents.map((e) => {
                  return (
                    <div key={e.id}>
                      {e.platformId}x{padNumber(e.contentNumber, 2)}
                      {` - ${e.title}`}
                    </div>
                  );
                })}
              </div>
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormats')}
          data={
            customFormats?.length ? (
              <EpisodeFormats formats={customFormats} />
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
