import React from 'react';
import Link, { LinkProps } from 'Components/Link/Link';
import getGamePath from 'Utilities/Game/getGamePath';

export interface GameTitleLinkProps extends LinkProps {
  gameId: number;
  titleSlug: string;
  title: string;
}

export default function GameTitleLink({
  gameId,
  titleSlug,
  title,
  ...linkProps
}: GameTitleLinkProps) {
  const link = getGamePath({ id: gameId, titleSlug });

  return (
    <Link to={link} {...linkProps}>
      {title}
    </Link>
  );
}
