import Game from 'Game/Game';

function getSeriesPath({ id, titleSlug }: Pick<Game, 'id' | 'titleSlug'>) {
  return `/game/${titleSlug}/${id}`;
}

export default getSeriesPath;
