import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import { inputTypes } from 'Helpers/Props';
import tagExistingOptions from 'Settings/ImportLists/ImportLists/tagExistingOptions';
import { TagExisting } from 'Settings/ImportLists/ImportLists/useImportLists';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './ManageImportListsEditModalContent.module.css';

interface SavePayload {
  enableAutomaticAdd?: boolean;
  tagExisting?: TagExisting;
}

interface ManageImportListsEditModalContentProps {
  importListIds: number[];
  onSavePress(payload: object): void;
  onModalClose(): void;
}

const NO_CHANGE = 'noChange';

const tagExistingWithNoChangeOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: NO_CHANGE,
    get value() {
      return translate('NoChange');
    },
    isDisabled: true,
  },
  ...tagExistingOptions,
];

const autoAddOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: NO_CHANGE,
    get value() {
      return translate('NoChange');
    },
    isDisabled: true,
  },
  {
    key: 'enabled',
    get value() {
      return translate('Enabled');
    },
  },
  {
    key: 'disabled',
    get value() {
      return translate('Disabled');
    },
  },
];

function ManageImportListsEditModalContent(
  props: ManageImportListsEditModalContentProps
) {
  const { importListIds, onSavePress, onModalClose } = props;

  const [enableAutomaticAdd, setEnableAutomaticAdd] = useState(NO_CHANGE);
  const [tagExisting, setTagExisting] = useState<
    TagExisting | typeof NO_CHANGE
  >(NO_CHANGE);

  const save = useCallback(() => {
    let hasChanges = false;
    const payload: SavePayload = {};

    if (enableAutomaticAdd !== NO_CHANGE) {
      hasChanges = true;
      payload.enableAutomaticAdd = enableAutomaticAdd === 'enabled';
    }

    if (tagExisting !== NO_CHANGE) {
      hasChanges = true;
      payload.tagExisting = tagExisting;
    }

    if (hasChanges) {
      onSavePress(payload);
    }

    onModalClose();
  }, [enableAutomaticAdd, tagExisting, onSavePress, onModalClose]);

  const onInputChange = useCallback(({ name, value }: InputChanged) => {
    switch (name) {
      case 'enableAutomaticAdd':
        setEnableAutomaticAdd(value as string);
        break;
      case 'tagExisting':
        setTagExisting(value as TagExisting);
        break;
      default:
        console.warn(`EditImportListModalContent Unknown Input: '${name}'`);
    }
  }, []);

  const selectedCount = importListIds.length;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('EditSelectedImportLists')}</ModalHeader>
      <ModalBody>
        <FormRow>
          <FormLabel>{translate('AutomaticAdd')}</FormLabel>

          <FormInput
            type={inputTypes.SELECT}
            name="enableAutomaticAdd"
            value={enableAutomaticAdd}
            values={autoAddOptions}
            onChange={onInputChange}
          />
        </FormRow>

        <ModalSection
          title={translate('ManageImportListsEditModalContentLibrarySection')}
        >
          <FormRow>
            <FormLabel>{translate('TagExisting')}</FormLabel>
            <FormInput
              type={inputTypes.SELECT}
              name="tagExisting"
              value={tagExisting}
              values={tagExistingWithNoChangeOptions}
              onChange={onInputChange}
            />
          </FormRow>
        </ModalSection>
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div className={styles.selected}>
          {translate('CountImportListsSelected', {
            count: selectedCount,
          })}
        </div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button onPress={save}>{translate('ApplyChanges')}</Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

export default ManageImportListsEditModalContent;
