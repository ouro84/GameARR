import Series from 'Game/Game';

function getSeriesPath({ id, titleSlug }: Pick<Series, 'id' | 'titleSlug'>) {
  return `/series/${titleSlug}/${id}`;
}

export default getSeriesPath;
