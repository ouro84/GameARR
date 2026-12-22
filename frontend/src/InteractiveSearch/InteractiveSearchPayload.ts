interface EpisodeSearchPayload {
  episodeId: number;
}

interface SeasonSearchPayload {
  gameId: number;
  platformId: number;
}

type InteractiveSearchPayload = EpisodeSearchPayload | SeasonSearchPayload;

export default InteractiveSearchPayload;
