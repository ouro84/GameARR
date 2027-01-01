import { throttle } from 'lodash';
import React, {
  RefObject,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { ListChildComponentProps, VariableSizeList } from 'react-window';
import { useAppDimensions } from 'App/appStore';
import { useSelect } from 'App/Select/SelectContext';
import useMeasure from 'Helpers/Hooks/useMeasure';
import ImportGameCard from './ImportGameCard';
import {
  getFailureReason,
  getImportGameSelection,
  ImportGameEligibility,
  ImportGameEligibilityResult,
} from './importGameEligibility';
import {
  ImportGameItem,
  ImportGameResult,
  useImportGameViewOption,
} from './importGameStore';
import styles from './ImportGameList.module.css';

const ITEM_HEIGHT = 112;
const ITEM_HEIGHT_COMPACT = 64;
const ITEM_HEIGHT_STACKED = 80;
const ITEM_HEIGHT_STACKED_FAILED = 176;
const STACKED_WIDTH = 960;

interface Row {
  duplicateIds: string[];
  eligibility: ImportGameEligibility;
  failureReason?: string;
  item: ImportGameItem;
}

interface ItemData {
  rows: Row[];
  isCompact: boolean;
  isStacked: boolean;
}

interface ImportGameListProps {
  items: ImportGameItem[];
  eligibility: ImportGameEligibilityResult;
  results: Record<string, ImportGameResult>;
  scrollerRef: RefObject<HTMLElement>;
}

function getWindowScrollTopPosition() {
  return document.documentElement.scrollTop || document.body.scrollTop || 0;
}

function Item({ index, style, data }: ListChildComponentProps<ItemData>) {
  const { rows, isCompact, isStacked } = data;
  const row = rows[index];

  if (!row) {
    return null;
  }

  return (
    <div style={style} className={styles.item}>
      <ImportGameCard
        item={row.item}
        duplicateIds={row.duplicateIds}
        eligibility={row.eligibility}
        failureReason={row.failureReason}
        isCompact={isCompact}
        isStacked={isStacked}
      />
    </div>
  );
}

function ImportGameList({
  items,
  eligibility,
  results,
  scrollerRef,
}: ImportGameListProps) {
  const {
    width: windowWidth,
    height: windowHeight,
    isSmallScreen,
  } = useAppDimensions();
  const { setItemStates, useHasItems, useSelectedIds } =
    useSelect<ImportGameItem>();
  const selectedIds = useSelectedIds();
  const compactRows = useImportGameViewOption('compactRows');

  const listRef = useRef<VariableSizeList<ItemData>>(null);
  const [measureRef, bounds] = useMeasure();
  const [size, setSize] = useState({ width: 0, height: 0 });

  const hasSelectItems = useHasItems();

  const rows = useMemo(() => {
    return items.map((item) => {
      const igdbId = item.selectedGame?.igdbId;

      return {
        item,
        duplicateIds:
          igdbId == null
            ? []
            : eligibility.duplicateIdsByIgdbId.get(igdbId) ?? [],
        eligibility: eligibility.eligibilityById.get(item.id) ?? 'unmatched',
        failureReason: getFailureReason(item, results[item.id]),
      };
    });
  }, [items, eligibility, results]);

  // Only the user selects an element: a proposed Game is never imported on its own
  useEffect(() => {
    const { duplicateIdsToDeselect } = getImportGameSelection(
      eligibility,
      selectedIds
    );

    setItemStates(
      rows.map(({ item: { id }, eligibility }) => {
        const isSelectable =
          eligibility === 'ready' || eligibility === 'duplicate';

        return {
          id,
          isDisabled: !isSelectable,
          isSelected:
            isSelectable && !duplicateIdsToDeselect.has(id) ? undefined : false,
        };
      })
    );
  }, [rows, eligibility, selectedIds, setItemStates]);

  const isStacked = size.width > 0 && size.width < STACKED_WIDTH;
  const isCompact = compactRows && !isStacked;

  const getItemSize = useCallback(
    (index: number) => {
      if (isCompact) {
        return ITEM_HEIGHT_COMPACT;
      }

      if (isStacked) {
        return rows[index]?.failureReason
          ? ITEM_HEIGHT_STACKED_FAILED
          : ITEM_HEIGHT_STACKED;
      }

      return ITEM_HEIGHT;
    },
    [rows, isCompact, isStacked]
  );

  const getItemKey = useCallback(
    (index: number, data: ItemData) => data.rows[index]?.item.id ?? index,
    []
  );

  useEffect(() => {
    listRef.current?.resetAfterIndex(0, true);
  }, [rows, isCompact, isStacked]);

  useEffect(() => {
    if (isSmallScreen) {
      setSize({
        width: windowWidth,
        height: windowHeight,
      });

      return;
    }

    if (bounds.width) {
      setSize({
        width: bounds.width,
        height: windowHeight,
      });
    }
  }, [isSmallScreen, windowWidth, windowHeight, bounds]);

  useEffect(() => {
    const currentScrollerRef = scrollerRef.current as HTMLElement;
    const currentScrollListener = isSmallScreen ? window : currentScrollerRef;

    const handleScroll = throttle(() => {
      const { offsetTop = 0 } = currentScrollerRef;
      const scrollTop =
        (isSmallScreen
          ? getWindowScrollTopPosition()
          : currentScrollerRef.scrollTop) - offsetTop;

      listRef.current?.scrollTo(scrollTop);
    }, 10);

    currentScrollListener.addEventListener('scroll', handleScroll);

    return () => {
      handleScroll.cancel();

      if (currentScrollListener) {
        currentScrollListener.removeEventListener('scroll', handleScroll);
      }
    };
  }, [isSmallScreen, listRef, scrollerRef]);

  if (!items.length || !hasSelectItems) {
    return null;
  }

  return (
    <div ref={measureRef}>
      <VariableSizeList<ItemData>
        ref={listRef}
        style={{
          width: '100%',
          height: '100%',
          overflow: 'none',
        }}
        width={size.width}
        height={size.height}
        itemCount={rows.length}
        itemKey={getItemKey}
        itemSize={getItemSize}
        estimatedItemSize={isStacked ? ITEM_HEIGHT_STACKED : ITEM_HEIGHT}
        itemData={{
          rows,
          isCompact,
          isStacked,
        }}
        overscanCount={20}
      >
        {Item}
      </VariableSizeList>
    </div>
  );
}

export default ImportGameList;
