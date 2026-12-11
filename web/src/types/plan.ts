// Mirrors the reading plan JSON returned by /api/plan

export type ReadingGoal = "CompleteQuran" | "Understand" | "BuildHabit";
export type DailyTime = "Short" | "Medium" | "Long";

export interface Portion {
  startVerseKey: string;
  endVerseKey: string;
  label: string;
  verseCount: number;
  estimatedMinutes: number;
}

export interface Plan {
  goal: ReadingGoal;
  dailyTime: DailyTime;
  versesPerDay: number;
  sessionsCompleted: number;
  versesRead: number;
  totalVerses: number;
  percentComplete: number;
  startedOn: string; // yyyy-mm-dd
  projectedFinishDate: string; // yyyy-mm-dd
  missedDays: number;
  completedToday: boolean;
  isFinished: boolean;
  currentPortion: Portion | null;
}

export interface PassageVerse {
  verseKey: string;
  surah: number;
  verse: number;
  arabicText: string;
  translation: { text: string; sourceName: string } | null;
}

export interface TodaySession {
  plan: Plan;
  verses: PassageVerse[];
}

export interface CompleteSessionResult {
  plan: Plan;
  completedPortion: Portion;
  reflectionSaved: boolean;
}
