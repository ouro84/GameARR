import Game from 'Game/Game';

function getGamePath({ id, titleSlug }: Pick<Game, 'id' | 'titleSlug'>) {
  return `/game/${titleSlug}/${id}`;
}

export default getGamePath;
