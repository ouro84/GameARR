import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Content from 'Content/Content';
import ContentTitleLink from 'Content/ContentTitleLink';
import Game from 'Game/Game';
import padNumber from 'Utilities/Number/padNumber';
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
                <div className={styles.contentNumber}>
                  {isMultiPort
                    ? `${content.platformId}x${padNumber(
                        content.contentNumber,
                        2
                      )}`
                    : content.contentNumber}
                </div>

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
