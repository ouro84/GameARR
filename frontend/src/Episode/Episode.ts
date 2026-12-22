import ModelBase from 'App/ModelBase';
import Series from 'Series/Series';

interface Episode extends ModelBase {
  gameId: number;
  tvdbId: number;
  contentFileId: number;
  platformId: number;
  contentNumber: number;
  releaseDate?: string;
  lastSearchTime?: string;
  runtime: number;
  overview: string;
  title: string;
  contentFile?: object;
  hasFile: boolean;
  monitored: boolean;
  grabbed?: boolean;
  game?: Series;
}

export default Episode;
