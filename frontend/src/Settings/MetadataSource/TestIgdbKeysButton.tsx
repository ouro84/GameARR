import React from 'react';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import { ApiError } from 'Utilities/Fetch/fetchJson';
import translate from 'Utilities/String/translate';

interface TestIgdbKeysButtonProps {
  isTesting: boolean;
  testError: ApiError | null;
  onPress: () => void;
}

function TestIgdbKeysButton({
  isTesting,
  testError,
  onPress,
}: TestIgdbKeysButtonProps) {
  const name = translate('Igdb');

  return (
    <SpinnerErrorButton
      isSpinning={isTesting}
      error={testError}
      pendingLabel={translate('ProviderTestInProgress', { name })}
      successLabel={translate('ProviderTestSuccessful', { name })}
      errorLabel={translate('ProviderTestFailed', { name })}
      onPress={onPress}
    >
      {translate('Test')}
    </SpinnerErrorButton>
  );
}

export default TestIgdbKeysButton;
