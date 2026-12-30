import React, { useCallback, useState } from 'react';
import SelectInput, { SelectInputOption } from 'Components/Form/SelectInput';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import { icons, sizes } from 'Helpers/Props';
import { Size } from 'Helpers/Props/sizes';
import translate from 'Utilities/String/translate';
import NamingOption from './NamingOption';
import TokenCase from './TokenCase';
import TokenSeparator from './TokenSeparator';
import { NamingSettingsModel } from './useNamingSettings';
import styles from './NamingModal.module.css';

interface Token {
  token: string;
  example: string;
  footNotes?: string;
  notes?: string[];
}

interface TokenGroup {
  legend: string;
  caption?: string;
  tokens: Token[];
  size?: Extract<Size, 'large'>;
  isFullFilename?: boolean;
}

function withFootNotes(
  tokens: Token[],
  notes: Record<string, string>
): Token[] {
  return tokens.map((token) =>
    token.footNotes
      ? {
          ...token,
          notes: token.footNotes
            .split(',')
            .map((id) => notes[id.trim()])
            .filter((note): note is string => note != null),
        }
      : token
  );
}

interface TokenFlags {
  platform: boolean;
  file: boolean;
}

type SeparatorInputOption = Omit<SelectInputOption, 'key'> & {
  key: TokenSeparator;
};

type CaseInputOption = Omit<SelectInputOption, 'key'> & {
  key: TokenCase;
};

const separatorOptions: SeparatorInputOption[] = [
  {
    key: ' ',
    get value() {
      return `${translate('Space')} ( )`;
    },
  },
  {
    key: '.',
    get value() {
      return `${translate('Period')} (.)`;
    },
  },
  {
    key: '_',
    get value() {
      return `${translate('Underscore')} (_)`;
    },
  },
  {
    key: '-',
    get value() {
      return `${translate('Dash')} (-)`;
    },
  },
];

const caseOptions: CaseInputOption[] = [
  {
    key: 'title',
    get value() {
      return translate('DefaultCase');
    },
  },
  {
    key: 'lower',
    get value() {
      return translate('Lowercase');
    },
  },
  {
    key: 'upper',
    get value() {
      return translate('Uppercase');
    },
  },
];

const fileNameTokens = [
  {
    token: '{Game Title} ({Game Year})',
    example: 'The Legend of Zelda - Breath of the Wild (2017)',
  },
  {
    token: '{Game TitleYear} [{Platform}]',
    example: 'The Legend of Zelda - Breath of the Wild (2017) [Switch]',
  },
  {
    token: '{Game.CleanTitleYear}.{Platform}',
    example: 'The.Legend.of.Zelda.Breath.of.the.Wild.2017.Switch',
  },
];

const gameTokens = [
  {
    token: '{Game Title}',
    example: 'The Legend of Zelda - Breath of the Wild',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitle}',
    example: 'The Legend of Zelda Breath of the Wild',
    footNotes: '1',
  },
  {
    token: '{Game TitleYear}',
    example: 'The Legend of Zelda - Breath of the Wild (2017)',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitleYear}',
    example: 'The Legend of Zelda Breath of the Wild 2017',
    footNotes: '1',
  },
  {
    token: '{Game TitleWithoutYear}',
    example: 'The Legend of Zelda - Breath of the Wild',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitleWithoutYear}',
    example: 'The Legend of Zelda Breath of the Wild',
    footNotes: '1',
  },
  {
    token: '{Game TitleThe}',
    example: 'Legend of Zelda - Breath of the Wild, The',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitleThe}',
    example: 'Legend of Zelda Breath of the Wild, The',
    footNotes: '1',
  },
  {
    token: '{Game TitleTheYear}',
    example: 'Legend of Zelda - Breath of the Wild, The (2017)',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitleTheYear}',
    example: 'Legend of Zelda Breath of the Wild, The 2017',
    footNotes: '1',
  },
  {
    token: '{Game TitleTheWithoutYear}',
    example: 'Legend of Zelda - Breath of the Wild, The',
    footNotes: '1',
  },
  {
    token: '{Game CleanTitleTheWithoutYear}',
    example: 'Legend of Zelda Breath of the Wild, The',
    footNotes: '1',
  },
  { token: '{Game TitleFirstCharacter}', example: 'L', footNotes: '1' },
  { token: '{Game Year}', example: '2017', footNotes: '2' },
];

const gameIdTokens = [{ token: '{IgdbId}', example: '7346' }];

const platformTokens = [{ token: '{Platform}', example: 'Switch' }];

const contentTitleTokens = [
  {
    token: '{Content Title}',
    example: "The Champions' Ballad",
    footNotes: '1',
  },
  {
    token: '{Content CleanTitle}',
    example: 'The Champions Ballad',
    footNotes: '1',
  },
];

const qualityTokens = [
  { token: '{Quality Full}', example: 'WEBDL-1080p Proper' },
  { token: '{Quality Title}', example: 'WEBDL-1080p' },
];

const otherTokens = [
  { token: '{Release Group}', example: 'Rls Grp', footNotes: '1' },
  { token: '{Custom Formats}', example: 'Verified Dump' },
  {
    token: '{Custom Format:FormatName}',
    example: 'Verified Dump',
    footNotes: '2',
  },
  { token: '{Release Hash}', example: 'ABCDEFGH' },
];

const originalTokens = [
  {
    token: '{Original Title}',
    example: 'The.Legend.of.Zelda.Breath.of.the.Wild.NSW-RlsGrp',
  },
  {
    token: '{Original Filename}',
    example: 'the.legend.of.zelda.breath.of.the.wild.nsw-rlsgrp',
  },
];

function getNamingTokenGroups({ platform, file }: TokenFlags): TokenGroup[] {
  const groups: TokenGroup[] = [];

  if (file) {
    groups.push({
      legend: translate('Presets'),
      caption: translate('NamingPresetsHelpText'),
      tokens: fileNameTokens,
      size: sizes.LARGE,
      isFullFilename: true,
    });
  }

  groups.push({
    legend: translate('Game'),
    tokens: withFootNotes(gameTokens, {
      1: translate('GameFootNote'),
      2: translate('GameYearFootNote'),
    }),
  });

  groups.push({ legend: translate('IgdbId'), tokens: gameIdTokens });

  if (platform) {
    groups.push({ legend: translate('Platform'), tokens: platformTokens });
  }

  if (file) {
    groups.push({
      legend: translate('ContentTitle'),
      tokens: withFootNotes(contentTitleTokens, {
        1: translate('ContentTitleFootNote'),
      }),
    });

    groups.push({ legend: translate('Quality'), tokens: qualityTokens });

    groups.push({
      legend: translate('Other'),
      tokens: withFootNotes(otherTokens, {
        1: translate('ReleaseGroupFootNote'),
        2: translate('CustomFormatFootNote'),
      }),
    });

    groups.push({
      legend: translate('Original'),
      tokens: originalTokens,
      size: sizes.LARGE,
    });
  }

  return groups;
}

export interface NamingModalOptions {
  name: keyof Pick<
    NamingSettingsModel,
    'standardContentFormat' | 'gameFolderFormat' | 'portFolderFormat'
  >;
  platform?: boolean;
  file?: boolean;
}

interface NamingModalProps extends NamingModalOptions {
  isOpen: boolean;
  value: string;
  onInputChange: ({ name, value }: { name: string; value: string }) => void;
  onModalClose: () => void;
}

function NamingModal(props: NamingModalProps) {
  const {
    isOpen,
    name,
    value,
    platform = false,
    file = false,
    onInputChange,
    onModalClose,
  } = props;

  const [tokenSeparator, setTokenSeparator] = useState<TokenSeparator>(' ');
  const [tokenCase, setTokenCase] = useState<TokenCase>('title');
  const [selectionStart, setSelectionStart] = useState<number | null>(null);
  const [selectionEnd, setSelectionEnd] = useState<number | null>(null);

  const handleTokenSeparatorChange = useCallback(
    ({ value }: { value: string }) => {
      setTokenSeparator(value as TokenSeparator);
    },
    [setTokenSeparator]
  );

  const handleTokenCaseChange = useCallback(
    ({ value }: { value: string }) => {
      setTokenCase(value as TokenCase);
    },
    [setTokenCase]
  );

  const handleInputSelectionChange = useCallback(
    (selectionStart: number | null, selectionEnd: number | null) => {
      setSelectionStart(selectionStart);
      setSelectionEnd(selectionEnd);
    },
    [setSelectionStart, setSelectionEnd]
  );

  const handleOptionPress = useCallback(
    ({
      isFullFilename,
      tokenValue,
    }: {
      isFullFilename: boolean;
      tokenValue: string;
    }) => {
      if (isFullFilename) {
        onInputChange({ name, value: tokenValue });
      } else if (selectionStart == null || selectionEnd == null) {
        onInputChange({
          name,
          value: `${value}${tokenValue}`,
        });
      } else {
        const start = value.substring(0, selectionStart);
        const end = value.substring(selectionEnd);
        const newValue = `${start}${tokenValue}${end}`;
        const caret = selectionStart + tokenValue.length;

        onInputChange({ name, value: newValue });

        setSelectionStart(caret);
        setSelectionEnd(caret);
      }
    },
    [name, value, selectionEnd, selectionStart, onInputChange]
  );

  const tokenGroups = getNamingTokenGroups({ platform, file });

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {file ? translate('FileNameTokens') : translate('FolderNameTokens')}
        </ModalHeader>

        <ModalBody>
          <div className={styles.builder}>
            <TextInput
              className={styles.formatInput}
              name={name}
              value={value}
              onChange={onInputChange}
              onSelectionChange={handleInputSelectionChange}
            />

            <div className={styles.controls}>
              <div className={styles.control}>
                <span className={styles.controlLabel}>
                  {translate('Separator')}
                </span>

                <SelectInput
                  className={styles.namingSelect}
                  name="separator"
                  value={tokenSeparator}
                  values={separatorOptions}
                  onChange={handleTokenSeparatorChange}
                />
              </div>

              <div className={styles.control}>
                <span className={styles.controlLabel}>
                  {translate('Capitalization')}
                </span>

                <SelectInput
                  className={styles.namingSelect}
                  name="case"
                  value={tokenCase}
                  values={caseOptions}
                  onChange={handleTokenCaseChange}
                />
              </div>
            </div>
          </div>

          <div className={styles.instruction}>
            <Icon name={icons.INFO} />
            <span>{translate('NamingTokenSelectHelpText')}</span>
          </div>

          {tokenGroups.map((group) => (
            <ModalSection key={group.legend} title={group.legend}>
              {group.caption ? (
                <p className={styles.caption}>{group.caption}</p>
              ) : null}

              <div className={styles.groups}>
                {group.tokens.map(({ token, example, notes }) => (
                  <NamingOption
                    key={token}
                    token={token}
                    example={example}
                    notes={notes}
                    isFullFilename={group.isFullFilename}
                    size={group.size}
                    tokenSeparator={tokenSeparator}
                    tokenCase={tokenCase}
                    onPress={handleOptionPress}
                  />
                ))}
              </div>
            </ModalSection>
          ))}
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>{translate('Close')}</Button>
        </ModalFooter>
      </ModalContent>
    </Modal>
  );
}

export default NamingModal;
