import React from 'react';
import { Navigate, useParams } from 'react-router';
import { usePlatforms } from 'Platform/usePlatforms';
import ImportGameContent from './ImportGameContent';

function ImportGame() {
  const { platformId = '' } = useParams<{ platformId: string }>();
  const { data: platforms } = usePlatforms();
  const platform = platforms.find(({ id }) => id === parseInt(platformId));

  // The list of platforms says where to choose a folder
  if (!platform?.path) {
    return <Navigate to="/add/import" replace={true} />;
  }

  return <ImportGameContent key={platform.id} platform={platform} />;
}

export default ImportGame;
