import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Content from 'Content/Content';
import ContentTitleLink from 'Content/ContentTitleLink';
import Game from 'Game/Game';
import useGetPlatformName from 'Platform/useGetPlatformName';
import translate from 'Utilities/String/translate';
import styles from './ContentTitleCellContent.module.css';

interface ContentTitleCellContentProps {
  contents: Content[];
  isMultiPort: boolean;
  game?: Game;
}

export default function ContentTitleCellContent({
  contents,
  isMultiPort,
  game,
}: ContentTitleCellContentProps) {
  const getPlatformName = useGetPlatformName();

  if (contents.length === 0 || !game) {
    return '-';
  }

  if (contents.length === 1) {
    const content = contents[0];

    return (
      <ContentTitleLink
        contentId={content.id}
        gameId={game.id}
        contentTitle={content.title}
        contentEntity="contents"
      />
    );
  }

  return (
    <Popover
      anchor={
        <span className={styles.multiple}>{translate('MultipleContents')}</span>
      }
      title={translate('ContentTitles')}
      body={
        <>
          {contents.map((content) => {
            return (
              <div key={content.id} className={styles.row}>
                {isMultiPort ? (
                  <div className={styles.platform}>
                    {getPlatformName(content.platformId)}
                  </div>
                ) : null}

                <ContentTitleLink
                  contentId={content.id}
                  gameId={game.id}
                  contentTitle={content.title}
                  contentEntity="contents"
                />
              </div>
            );
          })}
        </>
      }
      position="right"
    />
  );
}
