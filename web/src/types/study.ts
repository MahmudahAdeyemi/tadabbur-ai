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
