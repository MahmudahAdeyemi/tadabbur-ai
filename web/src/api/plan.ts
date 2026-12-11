import type { CompleteSessionResult, DailyTime, Plan, ReadingGoal, TodaySession } from "../types/plan";
import { ApiError, apiGet, apiPost } from "./client";

export const planApi = {
  /** The user's plan, or null if they haven't done onboarding yet. */
  async get(signal?: AbortSignal): Promise<Plan | null> {
    try {
      return await apiGet<Plan>("/api/plan", signal);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) return null;
      throw err;
    }
  },

  create: (goal: ReadingGoal, dailyTime: DailyTime) => apiPost<Plan>("/api/plan", { goal, dailyTime }),

  today: (signal?: AbortSignal) => apiGet<TodaySession>("/api/plan/today", signal),

  complete: (reflection: { text: string; prompt: string | null } | null) =>
    apiPost<CompleteSessionResult>("/api/plan/today/complete", { reflection }),
};
