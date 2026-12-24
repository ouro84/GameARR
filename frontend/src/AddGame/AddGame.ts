import Series from 'Game/Game';
import Language from 'Language/Language';

interface Folder {
  language: Language;
  folder: string;
}

interface AddSeries extends Series {
  folder: string;
  folders: Folder[];
  isExcluded: boolean;
}

export default AddSeries;
