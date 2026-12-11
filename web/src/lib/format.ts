import type { DailyTime, ReadingGoal } from "../types/plan";

/** "2027-03-14" → "14 March 2027" */
export function formatDate(isoDate: string): string {
  const [y, m, d] = isoDate.split("T")[0].split("-").map(Number);
  return new Date(y, m - 1, d).toLocaleDateString(undefined, { day: "numeric", month: "long", year: "numeric" });
}

export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

export const goalLabels: Record<ReadingGoal, { title: string; description: string }> = {
  CompleteQuran: { title: "Read the whole Quran", description: "Bigger daily portions so you finish from start to end." },
  Understand: { title: "Understand what I read", description: "A few verses a day, with explanations." },
  BuildHabit: { title: "Build a daily habit", description: "A steady, manageable amount every day." },
};

export const timeLabels: Record<DailyTime, string> = {
  Short: "5–10 minutes",
  Medium: "15–20 minutes",
  Long: "30 minutes or more",
};
