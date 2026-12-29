import React, { useCallback, useMemo, useState } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import TextInput from 'Components/Form/TextInput';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Scroller from 'Components/Scroller/Scroller';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Content from 'Content/Content';
import {
  setContentSelectionSort,
  useContentSelectionOptions,
} from 'Content/contentSelectionOptionsStore';
import useContents from 'Content/useContents';
import { kinds, scrollDirections } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import SelectContentRow from './SelectContentRow';
import styles from './SelectContentModalContent.module.css';

const columns = [
  {
    name: 'contentNumber',
    label: '#',
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    isVisible: true,
  },
  {
    name: 'releaseDate',
    label: () => translate('ReleaseDate'),
    isVisible: true,
  },
];

export interface SelectedContent {
  id: number;
  contents: Content[];
}

interface SelectContentModalContentProps {
  selectedIds: number[] | string[];
  gameId?: number;
  platformIds?: number[];
  selectedDetails?: string;
  modalTitle: string;
  onContentsSelect(selectedContents: SelectedContent[]): unknown;
  onModalClose(): unknown;
}

function useSelectableContents(
  gameId: number | undefined,
  platformIds: number[] = []
) {
  const isMultiPort = platformIds.length > 1;

  const result = useContents({
    gameId,
    platformId: isMultiPort ? undefined : platformIds[0],
    isSelection: true,
  });

  const data = useMemo(() => {
    return isMultiPort
      ? result.data.filter((e) => platformIds.includes(e.platformId))
      : result.data;
  }, [result.data, isMultiPort, platformIds]);

  return { ...result, data };
}

function SelectContentModalContentInner(props: SelectContentModalContentProps) {
  const {
    selectedIds,
    gameId,
    platformIds,
    selectedDetails,
    modalTitle,
    onContentsSelect,
    onModalClose,
  } = props;

  const [filter, setFilter] = useState('');

  const { isFetching, isFetched, data, error } = useSelectableContents(
    gameId,
    platformIds
  );
  const isMultiPort = (platformIds?.length ?? 0) > 1;

  const { sortKey, sortDirection } = useContentSelectionOptions();

  const {
    allSelected,
    allUnselected,
    selectedCount: selectedContentsCount,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Content>();

  const filterContentNumber = parseInt(filter);
  const errorMessage = getErrorMessage(error, translate('ContentsLoadError'));
  const selectedCount = selectedIds.length;
  const selectionIsValid =
    selectedContentsCount > 0 && selectedContentsCount % selectedCount === 0;

  const onFilterChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setFilter(value.toLowerCase());
    },
    [setFilter]
  );

  const onSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const onSortPress = useCallback(
    (newSortKey: string, newSortDirection?: SortDirection) => {
      setContentSelectionSort({
        sortKey: newSortKey,
        sortDirection: newSortDirection,
      });
    },
    []
  );

  const onContentsSelectWrapper = useCallback(() => {
    const contentIds: number[] = getSelectedIds();

    const selectedContents = data.reduce((acc: Content[], item) => {
      if (contentIds.indexOf(item.id) > -1) {
        acc.push(item);
      }

      return acc;
    }, []);

    const contentsPerFile = selectedContents.length / selectedIds.length;
    const sortedContents = selectedContents.sort((a, b) => {
      return a.platformId - b.platformId;
    });

    const mappedContents = selectedIds.map((id, index): SelectedContent => {
      const startingIndex = index * contentsPerFile;
      const contents = sortedContents.slice(
        startingIndex,
        startingIndex + contentsPerFile
      );

      return {
        id: id as number,
        contents,
      };
    });

    onContentsSelect(mappedContents);
  }, [selectedIds, data, getSelectedIds, onContentsSelect]);

  let details = selectedDetails;

  if (!details) {
    details =
      selectedCount > 1
        ? translate('CountSelectedFiles', { selectedCount })
        : translate('CountSelectedFile', { selectedCount });
  }

  const items = useMemo(() => {
    const { data: sorted } = clientSideFilterAndSort<Content>(data, {
      sortKey,
      sortDirection,
    });

    return isMultiPort
      ? [...sorted].sort((a, b) => a.platformId - b.platformId)
      : sorted;
  }, [data, sortKey, sortDirection, isMultiPort]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectEpisodesModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterEpisodesPlaceholder')}
          name="filter"
          value={filter}
          autoFocus={true}
          onChange={onFilterChange}
        />

        <Scroller className={styles.scroller} autoFocus={false}>
          {isFetching ? <LoadingIndicator /> : null}

          {error ? <div>{errorMessage}</div> : null}

          {isFetched && !!items.length ? (
            <Table
              columns={columns}
              selectAll={true}
              allSelected={allSelected}
              allUnselected={allUnselected}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onSortPress={onSortPress}
              onSelectAllChange={onSelectAllChange}
            >
              <TableBody>
                {items.map((item) => {
                  return item.title.toLowerCase().includes(filter) ||
                    item.contentNumber === filterContentNumber ? (
                    <SelectContentRow
                      key={item.id}
                      id={item.id}
                      platformId={isMultiPort ? item.platformId : undefined}
                      contentNumber={item.contentNumber}
                      title={item.title}
                      releaseDate={item.releaseDate}
                    />
                  ) : null;
                })}
              </TableBody>
            </Table>
          ) : null}

          {isFetched && !data.length
            ? translate('NoEpisodesFoundForSelectedSeason')
            : null}
        </Scroller>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.details}>{details}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectionIsValid}
            onPress={onContentsSelectWrapper}
          >
            {translate('SelectEpisodes')}
          </Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

function SelectContentModalContent(props: SelectContentModalContentProps) {
  const { data } = useSelectableContents(props.gameId, props.platformIds);

  return (
    <SelectProvider items={data}>
      <SelectContentModalContentInner {...props} />
    </SelectProvider>
  );
}

export default SelectContentModalContent;
