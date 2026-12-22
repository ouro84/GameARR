interface EpisodeSearchPayload {
  episodeId: number;
}

interface SeasonSearchPayload {
  gameId: number;
  seasonNumber: number;
}

type InteractiveSearchPayload = EpisodeSearchPayload | SeasonSearchPayload;

export default InteractiveSearchPayload;
