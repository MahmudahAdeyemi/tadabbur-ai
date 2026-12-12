// Mirrors /api/revision and /api/bookmarks

export type RevisionRating = "Weak" | "Okay" | "Strong";

export const DAILY_MINUTES = [5, 10, 20, 30, 45, 60] as const;

export interface RevisionQueueItem {
  page: number;
  juz: number;
  surahs: string;
  firstVerseKey: string;
  lastVerseKey: string;
  lastRating: RevisionRating | null;
  daysOverdue: number;
  firstTime: boolean;
}

export interface JuzStrength {
  juz: number;
  firstPage: number;
  lastPage: number;
  totalPages: number;
  memorisedPages: number;
  strong: number;
  okay: number;
  weak: number;
  notYetRevised: number;
  due: number;
}

export interface RevisionOverview {
  hasProfile: boolean;
  dailyMinutes: number;
  pagesPerDay: number;
  newVersesPerDay: number;
  memorisedPages: number;
  dueCount: number;
  today: RevisionQueueItem[];
  doneToday: RevisionQueueItem[];
  juz: JuzStrength[];
  pages: number[];
}

export interface RevisionVerse {
  verseKey: string;
  surah: number;
  verse: number;
  arabicText: string;
  firstWords: string;
  translation: string | null;
  audioUrl: string | null;
}

export interface RevisionPageData {
  page: number;
  juz: number;
  surahs: string;
  inRevision: boolean;
  lastRating: RevisionRating | null;
  dueOn: string | null;
  reciterName: string | null;
  verses: RevisionVerse[];
}

export interface RateResult {
  page: number;
  rating: RevisionRating;
  intervalDays: number;
  nextDueOn: string;
}

export interface Bookmark {
  verseKey: string;
  surah: number;
  surahName: string;
  verse: number;
  page: number;
  note: string | null;
  createdAt: string;
}
