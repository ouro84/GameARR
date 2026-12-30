import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import React, { useCallback, useContext, useEffect } from 'react';
import Content from 'Content/Content';
import useContent, { ContentEntity } from 'Content/useContent';
import {
  ContentFileContext,
  useContentFile,
} from 'ContentFile/ContentFileProvider';
import { useDeleteContentFile } from 'ContentFile/useContentFiles';
import Game from 'Game/Game';
import { useGame } from 'Game/useGames';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import ContentFileCard from './ContentFileCard';
import styles from './ContentSummary.module.css';

interface ContentSummaryProps {
  gameId: number;
  contentId: number;
  contentEntity: ContentEntity;
  contentFileId?: number;
}

function ContentSummary({
  gameId,
  contentId,
  contentEntity,
  contentFileId,
}: ContentSummaryProps) {
  const queryClient = useQueryClient();
  const { qualityProfileId, publisher } = useGame(gameId) as Game;

  const { releaseDate, overview } = useContent(
    contentId,
    contentEntity
  ) as Content;

  const { shortDateFormat, showRelativeDates, timeFormat } =
    useUiSettingsValues();

  const hasContentFileContext = !!useContext(ContentFileContext);
  const contentFile = useContentFile(contentFileId);

  const { deleteContentFile } = useDeleteContentFile(
    contentFileId!,
    contentEntity
  );

  const handleDeleteContentFile = useCallback(() => {
    deleteContentFile();
  }, [deleteContentFile]);

  const contentFilePath = contentFile?.path;

  useEffect(() => {
    if (hasContentFileContext && contentFileId && !contentFilePath) {
      queryClient.invalidateQueries({ queryKey: ['/contentFile'] });
    }
  }, [hasContentFileContext, contentFileId, contentFilePath, queryClient]);

  return (
    <div>
      <div className={styles.meta}>
        <div className={styles.metaItem}>
          <span className={styles.metaLabel}>
            {isBefore(releaseDate)
              ? translate('Released')
              : translate('ReleaseDate')}
          </span>

          <span className={styles.metaValue}>
            {releaseDate ? (
              <>
                {formatDateTime(releaseDate, shortDateFormat, timeFormat, {
                  includeRelativeDay: showRelativeDates,
                })}

                {showRelativeDates ? (
                  <span className={styles.relative}>
                    {' '}
                    ({moment(releaseDate).fromNow()})
                  </span>
                ) : null}
              </>
            ) : (
              translate('Tba')
            )}
          </span>
        </div>

        {publisher ? (
          <div className={styles.metaItem}>
            <span className={styles.metaLabel}>{translate('Publisher')}</span>
            <span className={styles.metaValue}>{publisher}</span>
          </div>
        ) : null}

        <div className={styles.metaItem}>
          <span className={styles.metaLabel}>
            {translate('QualityProfile')}
          </span>

          <span className={styles.metaValue}>
            <QualityProfileName qualityProfileId={qualityProfileId} />
          </span>
        </div>
      </div>

      <div className={styles.overview}>
        {overview || translate('NoContentOverview')}
      </div>

      {contentFile?.path ? (
        <ContentFileCard
          contentFile={contentFile}
          onDeleteContentFile={handleDeleteContentFile}
        />
      ) : null}
    </div>
  );
}

export default ContentSummary;
