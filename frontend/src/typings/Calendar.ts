import Episode from 'Episode/Episode';

export interface CalendarItem extends Omit<Episode, 'releaseDate'> {
  releaseDate: string;
}

export interface CalendarEvent extends CalendarItem {
  isGroup: false;
}

export interface CalendarEventGroup {
  isGroup: true;
  gameId: number;
  platformId: number;
  episodeIds: number[];
  events: CalendarItem[];
}

export type CalendarStatus =
  | 'downloaded'
  | 'downloading'
  | 'unmonitored'
  | 'onAir'
  | 'missing'
  | 'unaired';
