// Mirrors the JSON returned by GET /api/verses/{verseKey}

export interface VerseTranslation {
  text: string;
  sourceName: string;
}

export interface VerseTafsir {
  html: string; // comes from the tafsir source; always sanitise before rendering
  sourceName: string;
}

export interface VerseStudy {
  verseKey: string;
  arabicText: string;
  translation: VerseTranslation | null;
  tafsir: VerseTafsir | null;
}
