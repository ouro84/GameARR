import ModelBase from 'App/ModelBase';
import Game from 'Game/Game';

interface Content extends ModelBase {
  gameId: number;
  igdbId: number;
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
  game?: Game;
}

export default Content;
