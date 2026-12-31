import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Content from 'Content/Content';
import ContentSearchCell from 'Content/ContentSearchCell';
import ContentStatus from 'Content/ContentStatus';
import ContentTitleLink from 'Content/ContentTitleLink';
import PortContentNumber from 'Content/PortContentNumber';
import ContentFileLanguages from 'ContentFile/ContentFileLanguages';
import ContentFileReleaseCriteria from 'ContentFile/ContentFileReleaseCriteria';
import GameTitleLink from 'Game/GameTitleLink';
import { useGame } from 'Game/useGames';
import { SelectStateInputProps } from 'typings/props';
import styles from './CutoffUnmetRow.module.css';

interface CutoffUnmetRowProps {
  id: number;
  gameId: number;
  contentFileId?: number;
  platformId: number;
  contentNumber: number;
  releaseDate?: string;
  lastSearchTime?: string;
  title: string;
  columns: Column[];
}

function CutoffUnmetRow({
  id,
  gameId,
  contentFileId,
  platformId,
  contentNumber,
  releaseDate,
  lastSearchTime,
  title,
  columns,
}: CutoffUnmetRowProps) {
  const game = useGame(gameId);
  const { toggleSelected, useIsSelected } = useSelect<Content>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  if (!game || !contentFileId) {
    return null;
  }

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'games.sortTitle') {
          return (
            <TableRowCell key={name}>
              <GameTitleLink
                gameId={game.id}
                titleSlug={game.titleSlug}
                title={game.title}
              />
            </TableRowCell>
          );
        }

        if (name === 'contents.contentNumber') {
          return (
            <TableRowCell key={name} className={styles.content}>
              <PortContentNumber
                platformId={platformId}
                contentNumber={contentNumber}
              />
            </TableRowCell>
          );
        }

        if (name === 'contents.title') {
          return (
            <TableRowCell key={name}>
              <ContentTitleLink
                contentId={id}
                gameId={game.id}
                contentEntity="wanted.cutoffUnmet"
                contentTitle={title}
              />
            </TableRowCell>
          );
        }

        if (name === 'contents.releaseDate') {
          return <RelativeDateCell key={name} date={releaseDate} />;
        }

        if (name === 'contents.lastSearchTime') {
          return (
            <RelativeDateCell
              key={name}
              date={lastSearchTime}
              includeSeconds={true}
            />
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name} className={styles.languages}>
              <ContentFileLanguages contentFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'criteria') {
          return (
            <TableRowCell key={name}>
              <ContentFileReleaseCriteria contentFileId={contentFileId} />
            </TableRowCell>
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <ContentStatus
                contentId={id}
                contentFileId={contentFileId}
                contentEntity="wanted.cutoffUnmet"
              />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <ContentSearchCell
              key={name}
              contentId={id}
              gameId={game.id}
              gameTitle={game.title}
              platformId={platformId}
              contentNumber={contentNumber}
              contentTitle={title}
              contentEntity="wanted.cutoffUnmet"
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default CutoffUnmetRow;
