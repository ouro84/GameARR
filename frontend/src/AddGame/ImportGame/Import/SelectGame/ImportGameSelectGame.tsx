import {
  autoUpdate,
  flip,
  FloatingPortal,
  shift,
  size,
  useDismiss,
  useFloating,
  useInteractions,
} from '@floating-ui/react';
import React, {
  KeyboardEvent,
  MouseEvent,
  useCallback,
  useEffect,
  useId,
  useRef,
  useState,
} from 'react';
import { useLookupGames } from 'AddGame/AddNewGame/useAddGame';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import useDebounce from 'Helpers/Hooks/useDebounce';
import { icons, kinds } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import { ImportGameItem, updateImportGameItem } from '../importGameStore';
import ImportGameSearchResult from './ImportGameSearchResult';
import styles from './ImportGameSelectGame.module.css';

const DROPDOWN_MIN_WIDTH = 360;
const DROPDOWN_VIEWPORT_MARGIN = 12;

function handleResultsMouseDown(event: MouseEvent<HTMLDivElement>) {
  event.preventDefault();
}

interface ImportGameSelectGameProps {
  item: ImportGameItem;
}

function ImportGameSelectGame({ item }: ImportGameSelectGameProps) {
  const { id, element, selectedGame, isEditing } = item;
  const elementTitle = element.title;

  const [term, setTerm] = useState(elementTitle);
  const [editText, setEditText] = useState('');
  const [highlightedIndex, setHighlightedIndex] = useState(0);

  const inputRef = useRef<HTMLInputElement>(null);
  const resultsId = useId();

  const query = useDebounce(term, term ? 300 : 0);

  const { isFetching, isFetched, error, data } = useLookupGames(
    query,
    isEditing
  );

  const isOpen = isEditing && data.length > 0;

  // The next search starts from the title of the element again
  const stopEditing = useCallback(() => {
    updateImportGameItem({ id, isEditing: false });
    setTerm(elementTitle);
  }, [id, elementTitle]);

  const { refs, context, floatingStyles } = useFloating({
    middleware: [
      flip({ crossAxis: false, mainAxis: true }),
      shift({ padding: DROPDOWN_VIEWPORT_MARGIN }),
      size({
        apply({ rects, elements }) {
          const maxWidth =
            document.documentElement.clientWidth - DROPDOWN_VIEWPORT_MARGIN * 2;

          elements.floating.style.width = `${Math.min(
            Math.max(rects.reference.width, DROPDOWN_MIN_WIDTH),
            maxWidth
          )}px`;
        },
      }),
    ],
    open: isOpen,
    placement: 'bottom-start',
    whileElementsMounted: autoUpdate,
    onOpenChange: (open) => {
      if (!open) {
        stopEditing();
      }
    },
  });

  const dismiss = useDismiss(context);
  const { getReferenceProps, getFloatingProps } = useInteractions([dismiss]);

  const handleFocus = useCallback(() => {
    setEditText(selectedGame?.title ?? elementTitle);
  }, [elementTitle, selectedGame]);

  const handleFindGamePress = useCallback(() => {
    updateImportGameItem({ id, isEditing: true });
  }, [id]);

  const handleInputChange = useCallback(({ value }: InputChanged<string>) => {
    setEditText(value);
    setTerm(value);
    setHighlightedIndex(0);
  }, []);

  const handleGameSelect = useCallback(
    (igdbId: number) => {
      const nextGame = data.find((game) => game.igdbId === igdbId);

      if (!nextGame) {
        return;
      }

      updateImportGameItem({ id, selectedGame: nextGame, hasSearched: true });
      stopEditing();
      inputRef.current?.blur();
    },
    [id, data, stopEditing]
  );

  const handleKeyDown = useCallback(
    (event: KeyboardEvent<HTMLDivElement>) => {
      if (event.key === 'ArrowDown') {
        event.preventDefault();
        setHighlightedIndex((index) => Math.min(index + 1, data.length - 1));
      } else if (event.key === 'ArrowUp') {
        event.preventDefault();
        setHighlightedIndex((index) => Math.max(index - 1, 0));
      } else if (event.key === 'Enter') {
        const game = data[highlightedIndex];

        if (game) {
          event.preventDefault();
          handleGameSelect(game.igdbId);
        }
      } else if (event.key === 'Escape') {
        stopEditing();
        inputRef.current?.blur();
      }
    },
    [data, highlightedIndex, handleGameSelect, stopEditing]
  );

  // The card is no longer displayed
  useEffect(() => {
    return () => {
      updateImportGameItem({ id, isEditing: false });
    };
  }, [id]);

  useEffect(() => {
    setHighlightedIndex(0);
  }, [data]);

  useEffect(() => {
    if (isEditing) {
      inputRef.current?.focus();
      inputRef.current?.select();
    }
  }, [isEditing]);

  const activeRowId =
    isOpen && data.length > 0 ? `${resultsId}_${highlightedIndex}` : undefined;

  const hasWarning = !!error || (isFetched && !data.length);
  const warningTitle = error
    ? getErrorMessage(error) || error.message
    : translate('NoMatchFound');

  let gameControl: React.ReactNode = null;

  if (isEditing) {
    gameControl = (
      <div
        ref={refs.setReference}
        className={styles.field}
        role="combobox"
        aria-expanded={isOpen}
        aria-haspopup="grid"
        aria-controls={isOpen ? resultsId : undefined}
        aria-activedescendant={activeRowId}
        onKeyDown={handleKeyDown}
        {...getReferenceProps()}
      >
        <Icon className={styles.searchIcon} name={icons.SEARCH} />

        <TextInput
          ref={inputRef}
          className={styles.input}
          name={`${id}_game`}
          value={editText}
          placeholder={translate('SearchForGames')}
          onChange={handleInputChange}
          onFocus={handleFocus}
          onBlur={stopEditing}
        />

        <div className={styles.status}>
          {isFetching ? (
            <LoadingIndicator className={styles.loadingIndicator} size={20} />
          ) : null}

          {!isFetching && hasWarning ? (
            <Icon
              name={icons.WARNING}
              kind={kinds.WARNING}
              title={warningTitle}
            />
          ) : null}
        </div>
      </div>
    );
  } else if (selectedGame) {
    const { title, year } = selectedGame;
    const hasYearInTitle = title.includes(String(year));

    gameControl = (
      <Link
        className={styles.matchedGame}
        title={translate('ChangeMatch')}
        onPress={handleFindGamePress}
      >
        <span className={styles.matchedTitle}>{title}</span>

        {year > 0 && !hasYearInTitle ? (
          <span className={styles.matchedYear}>({year})</span>
        ) : null}

        <Icon className={styles.matchedIcon} name={icons.SEARCH} size={13} />
      </Link>
    );
  } else {
    gameControl = (
      <Button kind={kinds.DEFAULT} onPress={handleFindGamePress}>
        {translate('FindGame')}
      </Button>
    );
  }

  return (
    <>
      {gameControl}

      {isOpen ? (
        <FloatingPortal id="portal-root">
          <div
            ref={refs.setFloating}
            className={styles.contentContainer}
            style={floatingStyles}
            {...getFloatingProps()}
          >
            <div
              className={styles.results}
              role="grid"
              id={resultsId}
              onMouseDown={handleResultsMouseDown}
            >
              {data.map((game, index) => {
                return (
                  <ImportGameSearchResult
                    key={game.igdbId}
                    id={`${resultsId}_${index}`}
                    igdbId={game.igdbId}
                    title={game.title}
                    titleSlug={game.titleSlug}
                    year={game.year}
                    publisher={game.publisher}
                    isHighlighted={index === highlightedIndex}
                    onPress={handleGameSelect}
                  />
                );
              })}
            </div>
          </div>
        </FloatingPortal>
      ) : null}
    </>
  );
}

export default ImportGameSelectGame;
