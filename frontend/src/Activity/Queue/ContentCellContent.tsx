import Content from 'Content/Content';
import useGetPlatformName from 'Platform/useGetPlatformName';

interface ContentCellContentProps {
  contents: Content[];
}

export default function ContentCellContent({
  contents,
}: ContentCellContentProps) {
  const getPlatformName = useGetPlatformName();

  if (contents.length === 0) {
    return '-';
  }

  const platformIds = [...new Set(contents.map((c) => c.platformId))];

  return platformIds.map(getPlatformName).join(', ');
}
