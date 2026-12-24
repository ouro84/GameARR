import Game from 'Game/Game';
import Language from 'Language/Language';

interface Folder {
  language: Language;
  folder: string;
}

interface AddGame extends Game {
  folder: string;
  folders: Folder[];
  isExcluded: boolean;
}

export default AddGame;
