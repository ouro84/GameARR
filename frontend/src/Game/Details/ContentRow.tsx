import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import EpisodeFormats from 'Episode/EpisodeFormats';
import EpisodeNumber from 'Episode/EpisodeNumber';
import EpisodeSearchCell from 'Episode/EpisodeSearchCell';
import EpisodeStatus from 'Episode/EpisodeStatus';
import EpisodeTitleLink from 'Episode/EpisodeTitleLink';
import IndexerFlags from 'Episode/IndexerFlags';
import EpisodeFileLanguages from 'EpisodeFile/EpisodeFileLanguages';
import { useEpisodeFile } from 'EpisodeFile/EpisodeFileProvider';
import MediaInfo from 'EpisodeFile/MediaInfo';
import { useGame } from 'Game/useGames';
import { icons } from 'Helpers/Props';
import MediaInfoModel from 'typings/MediaInfo';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import formatRuntime from 'Utilities/Number/formatRuntime';
import translate from 'Utilities/String/translate';
import styles from './ContentRow.module.css';

interface ContentRowProps {
  id: number;
  gameId: number;
  contentFileId?: number;
  monitored: boolean;
  platformId: number;
  contentNumber: number;
  releaseDate?: string;
  runtime?: number;
  title: string;
  isSaving?: boolean;
  // contentFilePath?: string;
  // contentFileRelativePath?: string;
  // contentFileSize?: number;
  // releaseGroup?: string;
  // customFormats?: CustomFormat[];
  // customFormatScore: number;
  // indexerFlags?: number;
  mediaInfo?: MediaInfoModel;
  columns: Column[];
  onMonitorContentPress: (
    contentId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function ContentRow({
  id,
  gameId,
  contentFileId,
  monitored,
  platformId,
  contentNumber,
  releaseDate,
  runtime,
  title,
  isSaving,
  // contentFilePath,
  // contentFileRelativePath,
  // contentFileSize,
  // releaseGroup,
  // customFormats = [],
  // customFormatScore,
  // indexerFlags = 0,
  columns,
  onMonitorContentPress,
}: ContentRowProps) {
  const { title: gameTitle, monitored: gameMonitored } = useGame(gameId)!;
  const contentFile = useEpisodeFile(contentFileId);

  const customFormats = contentFile?.customFormats ?? [];
  const customFormatScore = contentFile?.customFormatScore ?? 0;

  const handleMonitorContentPress = useCallback(
    (monitored: boolean, options: { shiftKey: boolean }) => {
      onMonitorContentPress(id, monitored, options);
    },
    [id, onMonitorContentPress]
  );

  return (
    <TableRow>
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'monitored') {
          return (
            <TableRowCell key={name} className={styles.monitored}>
              <MonitorToggleButton
                monitored={monitored}
                isDisabled={!gameMonitored && !monitored}
                isSaving={isSaving}
                onPress={handleMonitorContentPress}
              />
            </TableRowCell>
          );
        }

        if (name === 'contentNumber') {
          return (
            <TableRowCell key={name} className={styles.contentNumber}>
              <EpisodeNumber
                seasonNumber={platformId}
                episodeNumber={contentNumber}
              />
            </TableRowCell>
          );
        }

        if (name === 'title') {
          return (
            <TableRowCell key={name} className={styles.title}>
              <EpisodeTitleLink
                episodeId={id}
                seriesId={gameId}
                episodeTitle={title}
                episodeEntity="episodes"
              />
            </TableRowCell>
          );
        }

        if (name === 'path') {
          return <TableRowCell key={name}>{contentFile?.path}</TableRowCell>;
        }

        if (name === 'relativePath') {
          return (
            <TableRowCell key={name}>{contentFile?.relativePath}</TableRowCell>
          );
        }

        if (name === 'releaseDate') {
          return <RelativeDateCell key={name} date={releaseDate} />;
        }

        if (name === 'runtime') {
          return (
            <TableRowCell key={name} className={styles.runtime}>
              {formatRuntime(runtime)}
            </TableRowCell>
          );
        }

        if (name === 'customFormats') {
          return (
            <TableRowCell key={name}>
              <EpisodeFormats formats={customFormats} />
            </TableRowCell>
          );
        }

        if (name === 'customFormatScore') {
          return (
            <TableRowCell key={name} className={styles.customFormatScore}>
              <Tooltip
                anchor={formatCustomFormatScore(
                  customFormatScore,
                  customFormats.length
                )}
                tooltip={<EpisodeFormats formats={customFormats} />}
                position="left"
              />
            </TableRowCell>
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name} className={styles.languages}>
              <EpisodeFileLanguages episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioInfo') {
          return (
            <TableRowCell key={name} className={styles.audio}>
              <MediaInfo type="audio" episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioLanguages') {
          return (
            <TableRowCell key={name} className={styles.audioLanguages}>
              <MediaInfo type="audioLanguages" episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'subtitleLanguages') {
          return (
            <TableRowCell key={name} className={styles.subtitles}>
              <MediaInfo type="subtitles" episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoCodec') {
          return (
            <TableRowCell key={name} className={styles.video}>
              <MediaInfo type="video" episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoDynamicRangeType') {
          return (
            <TableRowCell key={name} className={styles.videoDynamicRangeType}>
              <MediaInfo
                type="videoDynamicRangeType"
                episodeFileId={contentFileId}
              />
            </TableRowCell>
          );
        }

        if (name === 'size') {
          return (
            <TableRowCell key={name} className={styles.size}>
              {!!contentFile?.size && formatBytes(contentFile?.size)}
            </TableRowCell>
          );
        }

        if (name === 'releaseGroup') {
          return (
            <TableRowCell key={name} className={styles.releaseGroup}>
              {contentFile?.releaseGroup}
            </TableRowCell>
          );
        }

        if (name === 'indexerFlags') {
          return (
            <TableRowCell key={name} className={styles.indexerFlags}>
              {contentFile?.indexerFlags ? (
                <Popover
                  anchor={<Icon name={icons.FLAG} kind="default" />}
                  title={translate('IndexerFlags')}
                  body={
                    <IndexerFlags indexerFlags={contentFile?.indexerFlags} />
                  }
                  position="left"
                />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <EpisodeStatus episodeId={id} episodeFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <EpisodeSearchCell
              key={name}
              episodeId={id}
              episodeEntity="episodes"
              seriesId={gameId}
              seriesTitle={gameTitle}
              seasonNumber={platformId}
              episodeNumber={contentNumber}
              episodeTitle={title}
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default ContentRow;
