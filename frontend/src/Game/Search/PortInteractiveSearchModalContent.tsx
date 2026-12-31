import React, { useMemo, useRef, useState } from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { scrollDirections } from 'Helpers/Props';
import InteractiveSearch from 'InteractiveSearch/InteractiveSearch';
import InteractiveSearchFilters from 'InteractiveSearch/InteractiveSearchFilters';
import { useClearReleasesOnUnmount } from 'InteractiveSearch/useReleases';
import useGetPlatformName from 'Platform/useGetPlatformName';
import translate from 'Utilities/String/translate';
import styles from './PortInteractiveSearchModalContent.module.css';

export interface PortInteractiveSearchModalContentProps {
  contentCount: number;
  gameId: number;
  platformId: number;
  onModalClose(): void;
}

function PortInteractiveSearchModalContent({
  contentCount,
  gameId,
  platformId,
  onModalClose,
}: PortInteractiveSearchModalContentProps) {
  useClearReleasesOnUnmount({ gameId, platformId });
  const getPlatformName = useGetPlatformName();
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const searchPayload = useMemo(
    () => ({ gameId, platformId }),
    [gameId, platformId]
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {platformId === null
          ? translate('InteractiveSearchModalHeader')
          : translate('InteractiveSearchModalHeaderPort', {
              port: getPlatformName(platformId),
            })}
      </ModalHeader>

      <ModalBody ref={modalBodyRef} scrollDirection={scrollDirections.BOTH}>
        <div className={styles.filterRow}>
          <InteractiveSearchFilters
            searchPayload={searchPayload}
            filter={filter}
            onFilterChange={setFilter}
          />
        </div>

        <InteractiveSearch
          searchPayload={searchPayload}
          scrollerRef={modalBodyRef}
          filter={filter}
        />
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div>
          {translate('ContentsInPort', {
            contentCount,
          })}
        </div>

        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default PortInteractiveSearchModalContent;
