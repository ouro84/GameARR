import React, { useEffect } from 'react';
import { useNavigate, useParams } from 'react-router';
import NotFound from 'Components/NotFound';
import useGames from 'Game/useGames';
import usePrevious from 'Helpers/Hooks/usePrevious';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import GameDetails from './GameDetails';

function GameDetailsPage() {
  const { data: allGames } = useGames();
  const { seriesId: gameIdParam, titleSlug } = useParams<{
    seriesId?: string;
    titleSlug: string;
  }>();
  const navigate = useNavigate();

  const game = gameIdParam
    ? allGames.find((game) => game.id === Number(gameIdParam))
    : allGames.find((game) => game.titleSlug === titleSlug);

  const gameId = game?.id;
  const previousGameId = usePrevious(gameId);
  const previousGameIdParam = usePrevious(gameIdParam);

  useEffect(() => {
    if (game) {
      if (!gameIdParam || game.titleSlug !== titleSlug) {
        navigate(getSeriesPath(game), { replace: true });
      }

      return;
    }

    if (previousGameId !== undefined && gameIdParam === previousGameIdParam) {
      navigate('/');
    }
  }, [
    game,
    gameIdParam,
    titleSlug,
    previousGameId,
    previousGameIdParam,
    navigate,
  ]);

  if (!game) {
    return <NotFound message={translate('SeriesCannotBeFound')} />;
  }

  return <GameDetails gameId={game.id} />;
}

export default GameDetailsPage;
