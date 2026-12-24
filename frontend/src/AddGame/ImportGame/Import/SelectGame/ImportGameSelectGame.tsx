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
import useExistingGame from 'Game/useExistingGame';
import useDebounce from 'Helpers/Hooks/useDebounce';
import { icons, kinds } from 'Helpers/Props';
import { usePreferredMetadataLanguage } from 'Language/useLanguages';
import { InputChanged } from 'typings/inputs';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import {
  addToLookupQueue,
  removeFromLookupQueue,
  updateImportGameItem,
  useImportGameItem,
  useIsCurrentItemQueued,
  useIsCurrentLookupQueueItem,
} from '../importGameStore';
import ImportGameSearchResult from './ImportGameSearchResult';
import styles from './ImportGameSelectGame.module.css';

const DROPDOWN_MIN_WIDTH = 360;
const DROPDOWN_VIEWPORT_MARGIN = 12;

function handleResultsMouseDown(event: MouseEvent<HTMLDivElement>) {
  event.preventDefault();
}

interface ImportGameSelectGameProps {
  id: string;
  onEditingChange: (isEditing: boolean) => void;
}

function ImportGameSelectGame({
  id,
  onEditingChange,
}: ImportGameSelectGameProps) {
  const importGameItem = useImportGameItem(id);
  const { selectedGame, name } = importGameItem ?? {};
  const language = usePreferredMetadataLanguage();
  const existingGame = useExistingGame(selectedGame?.tvdbId);

  const [term, setTerm] = useState(name);
  const [editText, setEditText] = useState('');
  const [isEditing, setIsEditing] = useState(false);
  const [highlightedIndex, setHighlightedIndex] = useState(0);

  const inputRef = useRef<HTMLInputElement>(null);
  const resultsId = useId();

  const query = useDebounce(term, term ? 300 : 0);
  const isCurrentLookupQueueItem = useIsCurrentLookupQueueItem(id);
  const isQueued = useIsCurrentItemQueued(id);

  const { isFetching, isFetched, error, data } = useLookupGames(
    query,
    language,
    isCurrentLookupQueueItem
  );

  const errorMessage = getErrorMessage(error);
  const isLookingUpGames = isFetching || isQueued;
  const isOpen = isEditing && data.length > 0;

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
        setIsEditing(false);
      }
    },
  });

  const dismiss = useDismiss(context);
  const { getReferenceProps, getFloatingProps } = useInteractions([dismiss]);

  const handleFocus = useCallback(() => {
    setEditText(selectedGame?.title ?? name ?? '');
    setIsEditing(true);

    if (!selectedGame) {
      setTerm(name ?? '');
      addToLookupQueue(id);
    }
  }, [id, name, selectedGame]);

  const handleFindGamePress = useCallback(() => {
    setIsEditing(true);
  }, []);

  const handleBlur = useCallback(() => {
    setIsEditing(false);
  }, []);

  const handleInputChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setEditText(value);
      setTerm(value);
      setHighlightedIndex(0);

      if (value) {
        addToLookupQueue(id);
      } else {
        removeFromLookupQueue(id);
      }
    },
    [id]
  );

  const handleGameSelect = useCallback(
    (tvdbId: number) => {
      const nextGame = data.find((item) => item.tvdbId === tvdbId);

      if (!nextGame) {
        return;
      }

      updateImportGameItem({ id, selectedGame: nextGame });
      setIsEditing(false);
      inputRef.current?.blur();
    },
    [id, data]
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
        const item = data[highlightedIndex];

        if (item) {
          event.preventDefault();
          handleGameSelect(item.tvdbId);
        }
      } else if (event.key === 'Escape') {
        setIsEditing(false);
        inputRef.current?.blur();
      }
    },
    [data, highlightedIndex, handleGameSelect]
  );

  useEffect(() => {
    if (!isFetched) {
      return;
    }

    const canAutoMatch = !isEditing && !selectedGame && query === name;

    updateImportGameItem({
      id,
      hasSearched: true,
      selectedGame: canAutoMatch ? data[0] : selectedGame,
    });

    removeFromLookupQueue(id);
  }, [id, isFetched, data, selectedGame, isEditing, query, name]);

  useEffect(() => {
    onEditingChange(isEditing);

    return () => {
      onEditingChange(false);
    };
  }, [isEditing, onEditingChange]);

  useEffect(() => {
    setTerm(name);
  }, [name]);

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

  const hasWarning =
    !!error ||
    (isFetched && !selectedGame) ||
    (!!selectedGame && !!existingGame);

  let warningTitle = translate('Existing');

  if (error) {
    warningTitle = errorMessage;
  } else if (isFetched && !selectedGame) {
    warningTitle = translate('NoMatchFound');
  }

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
          name={`${id}_series`}
          value={editText}
          placeholder={translate('SearchForSeries')}
          onChange={handleInputChange}
          onFocus={handleFocus}
          onBlur={handleBlur}
        />

        <div className={styles.status}>
          {isLookingUpGames ? (
            <LoadingIndicator className={styles.loadingIndicator} size={20} />
          ) : null}

          {!isLookingUpGames && hasWarning ? (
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
        {translate('FindSeries')}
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
              {data.map((item, index) => {
                return (
                  <ImportGameSearchResult
                    key={item.tvdbId}
                    id={`${resultsId}_${index}`}
                    tvdbId={item.tvdbId}
                    title={item.title}
                    year={item.year}
                    network={item.network}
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
