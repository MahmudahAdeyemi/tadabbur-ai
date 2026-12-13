// Mirrors /api/reader

export interface SurahListItem {
  number: number;
  name: string;
  arabicName: string;
  meaning: string;
  revelationPlace: "Meccan" | "Medinan";
  verseCount: number;
  startPage: number;
  juz: number;
}

export interface ReaderVerse {
  verseKey: string;
  verse: number;
  arabicText: string;
  translation: string | null;
  audioUrl: string | null;
  page: number;
}

export interface ReaderChunk {
  surah: SurahListItem;
  from: number;
  to: number;
  nextFrom: number | null;
  previousFrom: number | null;
  showBismillah: boolean;
  translationName: string | null;
  reciterName: string | null;
  verses: ReaderVerse[];
}

export interface LastRead {
  surah: number;
  verse: number;
  name: string;
  at: string;
}
