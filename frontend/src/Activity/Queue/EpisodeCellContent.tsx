import React from 'react';
import Episode from 'Episode/Episode';
import SeasonEpisodeNumber from 'Episode/SeasonEpisodeNumber';
import formatSeasonNumbers from 'Season/formatSeasonNumbers';

interface EpisodeCellContentProps {
  episodes: Episode[];
  isFullPort: boolean;
  seasonNumbers: number[];
}

export default function EpisodeCellContent({
  episodes,
  isFullPort,
  seasonNumbers,
}: EpisodeCellContentProps) {
  if (episodes.length === 0) {
    return '-';
  }

  if (isFullPort && seasonNumbers.length) {
    return formatSeasonNumbers(seasonNumbers);
  }

  if (episodes.length === 1) {
    const episode = episodes[0];

    return (
      <SeasonEpisodeNumber
        seasonNumber={episode.platformId}
        episodeNumber={episode.contentNumber}
      />
    );
  }

  const firstEpisode = episodes[0];
  const lastEpisode = episodes[episodes.length - 1];

  return (
    <>
      <SeasonEpisodeNumber
        seasonNumber={firstEpisode.platformId}
        episodeNumber={firstEpisode.contentNumber}
      />
      {' - '}
      <SeasonEpisodeNumber
        seasonNumber={lastEpisode.platformId}
        episodeNumber={lastEpisode.contentNumber}
      />
    </>
  );
}
