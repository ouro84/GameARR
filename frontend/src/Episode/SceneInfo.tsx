import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import translate from 'Utilities/String/translate';
import styles from './SceneInfo.module.css';

interface SceneInfoProps {
  sceneSeasonNumber?: number;
  sceneEpisodeNumber?: number;
  sceneAbsoluteEpisodeNumber?: number;
  seriesType?: string;
}

function SceneInfo(props: SceneInfoProps) {
  const {
    sceneSeasonNumber,
    sceneEpisodeNumber,
    sceneAbsoluteEpisodeNumber,
    seriesType,
  } = props;

  return (
    <DescriptionList className={styles.descriptionList}>
      {sceneSeasonNumber === undefined ? null : (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Season')}
          data={sceneSeasonNumber}
        />
      )}

      {sceneEpisodeNumber === undefined ? null : (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Episode')}
          data={sceneEpisodeNumber}
        />
      )}

      {seriesType === 'anime' && sceneAbsoluteEpisodeNumber !== undefined ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Absolute')}
          data={sceneAbsoluteEpisodeNumber}
        />
      ) : null}
    </DescriptionList>
  );
}

export default SceneInfo;
