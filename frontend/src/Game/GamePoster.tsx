import React from 'react';
import GameImage, { GameImageProps } from './GameImage';

const posterPlaceholder =
  'data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI2ODAiIGhlaWdodD0iMTAwMCIgdmlld0JveD0iMCAwIDY4MCAxMDAwIj48cGF0aCBmaWxsPSIjMmYyZjJmIiBkPSJNMCAwaDY4MHYxMDAwSDB6Ii8+PGcgdHJhbnNmb3JtPSJ0cmFuc2xhdGUoODAgMjQwKSBzY2FsZSgxLjAxNTYyKSI+PGNpcmNsZSBjeD0iMjU2IiBjeT0iMjU2IiByPSIyNTYiIGZpbGw9IiMzODM4MzgiLz48cGF0aCBmaWxsPSIjMmYyZjJmIiBkPSJNMTgwIDcwYTI2IDI2IDAgMCAxIDI2IC0yNmgxMDBhMjYgMjYgMCAwIDEgMjYgMjZWMTgwSDQ0MmEyNiAyNiAwIDAgMSAyNiAyNnYxMDBhMjYgMjYgMCAwIDEgLTI2IDI2SDMzMlY0NDJhMjYgMjYgMCAwIDEgLTI2IDI2aC0xMDBhMjYgMjYgMCAwIDEgLTI2IC0yNlYzMzJINzBhMjYgMjYgMCAwIDEgLTI2IC0yNnYtMTAwYTI2IDI2IDAgMCAxIDI2IC0yNkgxODBaIi8+PGNpcmNsZSBjeD0iMjU2IiBjeT0iMjU2IiByPSI2MiIgZmlsbD0iIzM4MzgzOCIvPjwvZz48L3N2Zz4=';

type GamePosterProps = Omit<GameImageProps, 'coverType' | 'placeholder'>;

function GamePoster(props: GamePosterProps) {
  return (
    <GameImage {...props} coverType="poster" placeholder={posterPlaceholder} />
  );
}

export default GamePoster;
