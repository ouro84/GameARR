import React, { useCallback, useMemo } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { inputTypes } from 'Helpers/Props';
import { CustomFormatItem, PreferenceProfile } from 'Platform/usePlatforms';
import { InputChanged } from 'typings/inputs';
import { ValidationError } from 'typings/pending';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';

interface CustomFormatScoresProps {
  items: CustomFormatItem[];
  minScore: number;
  errors: ValidationError[];
  minScoreErrors: ValidationError[];
  onChange: (changes: Partial<PreferenceProfile>) => void;
}

function CustomFormatScores({
  items,
  minScore,
  errors,
  minScoreErrors,
  onChange,
}: CustomFormatScoresProps) {
  const sortedItems = useMemo(
    () => [...items].sort(sortByProp('name')),
    [items]
  );

  const handleScoreChange = useCallback(
    ({ name, value }: InputChanged<number | null>) => {
      onChange({
        customFormatItems: items.map((item) =>
          item.format === Number(name) ? { ...item, score: value ?? 0 } : item
        ),
      });
    },
    [items, onChange]
  );

  const handleMinScoreChange = useCallback(
    ({ value }: InputChanged<number | null>) => {
      onChange({ minCustomFormatScore: value ?? 0 });
    },
    [onChange]
  );

  return (
    <>
      <FormInputHelpText text={translate('CustomFormatScoresHelpText')} />

      {errors.map(({ errorMessage }) => (
        <FormInputHelpText
          key={errorMessage}
          text={errorMessage}
          isError={true}
        />
      ))}

      <FormRow>
        <FormLabel>{translate('MinimumCustomFormatScore')}</FormLabel>
        <FormInputHelpText
          text={translate('MinimumCustomFormatScoreHelpText')}
        />
        <FormInput
          type={inputTypes.NUMBER}
          name="minCustomFormatScore"
          value={minScore}
          placeholder="0"
          errors={minScoreErrors}
          onChange={handleMinScoreChange}
        />
      </FormRow>

      {sortedItems.map(({ format, name, score }) => (
        <FormRow key={format}>
          <FormLabel>{name}</FormLabel>
          <FormInput
            type={inputTypes.NUMBER}
            name={format.toString()}
            value={score}
            placeholder="0"
            onChange={handleScoreChange}
          />
        </FormRow>
      ))}
    </>
  );
}

export default CustomFormatScores;
