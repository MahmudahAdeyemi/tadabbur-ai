// Mirrors /api/memorise

export type MemorisationStatus = "NeedsPractice" | "Memorised";

export interface SurahSummary {
  number: number;
  name: string;
  verseCount: number;
}

export interface MemoriseVerse {
  verseKey: string;
  verse: number;
  arabicText: string;
  translation: string | null;
  audioUrl: string | null;
  status: MemorisationStatus | null;
}

export interface MemoriseSection {
  surah: number;
  surahName: string;
  surahVerseCount: number;
  from: number;
  to: number;
  reciterName: string | null;
  memorisedInSection: number;
  verses: MemoriseVerse[];
}

export interface MemorisationProgress {
  totalMemorised: number;
  lastSurah: number | null;
  lastSurahName: string | null;
  nextVerse: number | null;
}
