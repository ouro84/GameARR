import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';

interface ContentFormatsProps {
  formats: CustomFormat[];
}

function ContentFormats({ formats }: ContentFormatsProps) {
  return (
    <div>
      {formats.map(({ id, name }) => (
        <Label key={id} kind={kinds.INFO}>
          {name}
        </Label>
      ))}
    </div>
  );
}

export default ContentFormats;
