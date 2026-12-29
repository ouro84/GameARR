import React from 'react';
import Content from 'Content/Content';
import PortContentNumber from 'Content/PortContentNumber';
import formatPorts from 'Port/formatPorts';

interface EpisodeCellContentProps {
  episodes: Content[];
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
    return formatPorts(seasonNumbers);
  }

  if (episodes.length === 1) {
    const episode = episodes[0];

    return (
      <PortContentNumber
        platformId={episode.platformId}
        contentNumber={episode.contentNumber}
      />
    );
  }

  const firstEpisode = episodes[0];
  const lastEpisode = episodes[episodes.length - 1];

  return (
    <>
      <PortContentNumber
        platformId={firstEpisode.platformId}
        contentNumber={firstEpisode.contentNumber}
      />
      {' - '}
      <PortContentNumber
        platformId={lastEpisode.platformId}
        contentNumber={lastEpisode.contentNumber}
      />
    </>
  );
}
