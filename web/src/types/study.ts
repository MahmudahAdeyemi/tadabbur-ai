// Mirrors /api/study and /api/reflections

export interface Explanation {
  verseKey: string;
  question: string | null;
  explanation: string;
  keyPoints: string[];
  isRulingRequest: boolean;
  answeredFromSources: boolean;
  tafsirSource: string;
  translationSource: string | null;
}

export interface ReflectionPrompts {
  startVerseKey: string;
  endVerseKey: string;
  prompts: string[];
  generated: boolean;
}

export interface Reflection {
  id: string;
  startVerseKey: string;
  endVerseKey: string;
  passageLabel: string;
  prompt: string | null;
  text: string;
  createdAt: string;
}

export interface TopicSuggestion {
  slug: string;
  title: string;
  description: string;
}

export interface TopicVerse {
  verseKey: string;
  surahName: string;
  arabicText: string;
  translation: string | null;
  translationSource: string | null;
  tafsirExcerpt: string | null;
  tafsirSource: string | null;
}

export interface OutlinePoint {
  title: string;
  explanation: string;
  verseKeys: string[];
}

export interface TopicStudy {
  topic: string;
  isSuggestedTopic: boolean;
  verses: TopicVerse[];
  /** Missing when the AI couldn't write the outline; the verses and tafsir are still there. */
  outline: TopicOutline | null;
  disclaimer: string;
  outlineError: string | null;
}

export interface TopicOutline {
  introduction: string;
  points: OutlinePoint[];
  reflectionQuestions: string[];
  closingReminder: string;
}
