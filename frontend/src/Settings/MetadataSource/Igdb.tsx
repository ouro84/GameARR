import React from 'react';
import InlineMarkdown from 'Components/Markdown/InlineMarkdown';
import SectionHeading from 'Components/SectionHeading';
import translate from 'Utilities/String/translate';

function Igdb() {
  return (
    <SectionHeading
      title={translate('Igdb')}
      description={
        <InlineMarkdown
          data={translate('GameInformationIsProvidedByIgdb', {
            url: 'https://www.igdb.com',
          })}
        />
      }
    />
  );
}

export default Igdb;
