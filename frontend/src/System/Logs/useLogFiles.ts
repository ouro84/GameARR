import useApiQuery from 'Helpers/Hooks/useApiQuery';
import LogFile from 'typings/LogFile';

export default function useLogFiles() {
  return useApiQuery<LogFile[]>({
    path: '/log/file',
  });
}
