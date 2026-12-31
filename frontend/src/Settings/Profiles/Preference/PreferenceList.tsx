import { arrayMove, move } from '@dnd-kit/helpers';
import { DragDropProvider, DragEndEvent, DragOverEvent } from '@dnd-kit/react';
import React, {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import { PreferenceItem } from 'Platform/usePlatforms';
import { InputChanged } from 'typings/inputs';
import { ValidationError } from 'typings/pending';
import translate from 'Utilities/String/translate';
import PreferenceListItem from './PreferenceListItem';
import SortablePreferenceListItem from './SortablePreferenceListItem';
import styles from './PreferenceList.module.css';

// Longer lists hide their refused values until the user asks for them
const MAX_EXPANDED_ITEMS = 8;

const MIN_SEARCHABLE_ITEMS = 20;

interface PreferenceListProps<T extends PreferenceItem> {
  title: string;
  items: T[];
  errors: ValidationError[];
  getLabel: (item: T) => string;
  onChange: (items: T[]) => void;
}

interface ToggledRow {
  isAllowed: boolean;
  index: number;
}

function PreferenceList<T extends PreferenceItem>({
  title,
  items,
  errors,
  getLabel,
  onChange,
}: PreferenceListProps<T>) {
  const sectionRef = useRef<HTMLElement>(null);
  const allowedRef = useRef<HTMLDivElement>(null);
  const refusedRef = useRef<HTMLDivElement>(null);
  const toggledRow = useRef<ToggledRow | null>(null);

  const [isExpanded, setIsExpanded] = useState(
    items.length <= MAX_EXPANDED_ITEMS
  );
  const [search, setSearch] = useState('');
  const [draggedLabels, setDraggedLabels] = useState<string[] | null>(null);

  const itemsByLabel = useMemo(
    () => new Map(items.map((item) => [getLabel(item), item])),
    [items, getLabel]
  );

  const { allowed, refused } = useMemo(() => {
    const allowed: string[] = [];
    const refused: string[] = [];

    itemsByLabel.forEach((item, label) => {
      (item.allowed ? allowed : refused).push(label);
    });

    return {
      allowed,
      refused: refused.sort((a, b) => a.localeCompare(b)),
    };
  }, [itemsByLabel]);

  const displayedAllowed = draggedLabels ?? allowed;
  const displayedRefused = refused.filter((label) =>
    label.toLowerCase().includes(search.trim().toLowerCase())
  );

  const handleOrderChange = useCallback(
    (newAllowed: string[], newRefused: string[]) => {
      const toItems = (labels: string[], isAllowed: boolean) =>
        labels.map((label) => ({
          ...itemsByLabel.get(label)!,
          allowed: isAllowed,
        }));

      onChange([...toItems(newAllowed, true), ...toItems(newRefused, false)]);
    },
    [itemsByLabel, onChange]
  );

  const handleAllowedChange = useCallback(
    (label: string, isAllowed: boolean, index: number) => {
      toggledRow.current = { isAllowed, index };

      if (isAllowed) {
        handleOrderChange(
          [...allowed, label],
          refused.filter((other) => other !== label)
        );
      } else {
        handleOrderChange(
          allowed.filter((other) => other !== label),
          [...refused, label]
        );
      }
    },
    [allowed, refused, handleOrderChange]
  );

  const handleMove = useCallback(
    (label: string, offset: number) => {
      const index = allowed.indexOf(label);

      handleOrderChange(arrayMove(allowed, index, index + offset), refused);
    },
    [allowed, refused, handleOrderChange]
  );

  const handleDragStart = useCallback(() => {
    setDraggedLabels(allowed);
  }, [allowed]);

  const handleDragOver = useCallback((event: DragOverEvent) => {
    setDraggedLabels((current) => (current ? move(current, event) : current));
  }, []);

  const handleDragEnd = useCallback(
    (event: DragEndEvent) => {
      if (draggedLabels && !event.canceled) {
        handleOrderChange(move(draggedLabels, event), refused);
      }

      setDraggedLabels(null);
    },
    [draggedLabels, refused, handleOrderChange]
  );

  const handleExpandPress = useCallback(() => {
    setIsExpanded((current) => !current);
    setSearch('');
  }, []);

  const handleSearchChange = useCallback(({ value }: InputChanged<string>) => {
    setSearch(value);
  }, []);

  // A toggled row leaves its list: the focus goes to the row that takes its place
  useEffect(() => {
    if (!toggledRow.current) {
      return;
    }

    const { isAllowed, index } = toggledRow.current;
    const list = isAllowed ? refusedRef.current : allowedRef.current;
    const checkboxes =
      list?.querySelectorAll<HTMLElement>('input[type="checkbox"]') ?? [];

    const target =
      checkboxes[Math.min(index, checkboxes.length - 1)] ??
      sectionRef.current?.querySelector<HTMLElement>('input, button');

    toggledRow.current = null;
    target?.focus();
  }, [items]);

  return (
    <section ref={sectionRef} aria-label={title}>
      <h3 className={styles.heading}>{title}</h3>

      {displayedAllowed.length ? (
        <DragDropProvider
          onDragStart={handleDragStart}
          onDragOver={handleDragOver}
          onDragEnd={handleDragEnd}
        >
          <div ref={allowedRef} className={styles.list}>
            {displayedAllowed.map((label, index) => (
              <SortablePreferenceListItem
                key={label}
                label={label}
                index={index}
                isLast={index === displayedAllowed.length - 1}
                onAllowedChange={handleAllowedChange}
                onMove={handleMove}
              />
            ))}
          </div>
        </DragDropProvider>
      ) : null}

      {errors.map(({ errorMessage }) => (
        <FormInputHelpText
          key={errorMessage}
          text={errorMessage}
          isError={true}
        />
      ))}

      {refused.length ? (
        <>
          {items.length > MAX_EXPANDED_ITEMS ? (
            <button
              className={styles.refusedButton}
              type="button"
              aria-expanded={isExpanded}
              onClick={handleExpandPress}
            >
              {translate('RefusedCount', { count: refused.length })}
              <Icon
                name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
                size={14}
              />
            </button>
          ) : (
            <div className={styles.refusedHeading}>
              {translate('RefusedCount', { count: refused.length })}
            </div>
          )}

          {isExpanded && items.length >= MIN_SEARCHABLE_ITEMS ? (
            <TextInput
              name="search"
              value={search}
              placeholder={translate('Search')}
              onChange={handleSearchChange}
            />
          ) : null}

          {isExpanded && displayedRefused.length ? (
            <div ref={refusedRef} className={styles.refusedList}>
              {displayedRefused.map((label, index) => (
                <PreferenceListItem
                  key={label}
                  label={label}
                  index={index}
                  isAllowed={false}
                  onAllowedChange={handleAllowedChange}
                />
              ))}
            </div>
          ) : null}

          {isExpanded && !displayedRefused.length ? (
            <p className={styles.noMatch}>{translate('NoMatchFound')}</p>
          ) : null}
        </>
      ) : null}
    </section>
  );
}

export default PreferenceList;
