import React from 'react';
import GameImage, { GameImageProps } from './GameImage';

const bannerPlaceholder =
  'data:image/svg+xml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHdpZHRoPSI3NTgiIGhlaWdodD0iMTQwIiB2aWV3Qm94PSIwIDAgNzU4IDE0MCI+PHBhdGggZmlsbD0iIzJmMmYyZiIgZD0iTTAgMGg3NTh2MTQwSDB6Ii8+PGcgdHJhbnNmb3JtPSJ0cmFuc2xhdGUoMzI3IDE4KSBzY2FsZSgwLjIwMzEyNSkiPjxjaXJjbGUgY3g9IjI1NiIgY3k9IjI1NiIgcj0iMjU2IiBmaWxsPSIjMzgzODM4Ii8+PHBhdGggZmlsbD0iIzJmMmYyZiIgZD0iTTE4MCA3MGEyNiAyNiAwIDAgMSAyNiAtMjZoMTAwYTI2IDI2IDAgMCAxIDI2IDI2VjE4MEg0NDJhMjYgMjYgMCAwIDEgMjYgMjZ2MTAwYTI2IDI2IDAgMCAxIC0yNiAyNkgzMzJWNDQyYTI2IDI2IDAgMCAxIC0yNiAyNmgtMTAwYTI2IDI2IDAgMCAxIC0yNiAtMjZWMzMySDcwYTI2IDI2IDAgMCAxIC0yNiAtMjZ2LTEwMGEyNiAyNiAwIDAgMSAyNiAtMjZIMTgwWiIvPjxjaXJjbGUgY3g9IjI1NiIgY3k9IjI1NiIgcj0iNjIiIGZpbGw9IiMzODM4MzgiLz48L2c+PC9zdmc+';

type GameBannerProps = Omit<GameImageProps, 'coverType' | 'placeholder'>;

function GameBanner(props: GameBannerProps) {
  return (
    <GameImage {...props} coverType="banner" placeholder={bannerPlaceholder} />
  );
}

export default GameBanner;
