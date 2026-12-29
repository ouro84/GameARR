interface ContentSearchPayload {
  contentId: number;
}

interface PortSearchPayload {
  gameId: number;
  platformId: number;
}

type InteractiveSearchPayload = ContentSearchPayload | PortSearchPayload;

export default InteractiveSearchPayload;
