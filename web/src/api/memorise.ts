import type { MemorisationProgress, MemorisationStatus, MemoriseSection, SurahSummary } from "../types/memorise";
import { apiGet, apiRequest } from "./client";

export const memoriseApi = {
  surahs: (signal?: AbortSignal) => apiGet<SurahSummary[]>("/api/memorise/surahs", signal),

  section: (surah: number, from: number, signal?: AbortSignal) =>
    apiGet<MemoriseSection>(`/api/memorise/${surah}?from=${from}`, signal),

  setStatus: (verseKey: string, status: MemorisationStatus) =>
    apiRequest<void>(`/api/memorise/verses/${encodeURIComponent(verseKey)}`, { method: "PUT", body: { status } }),

  progress: (signal?: AbortSignal) => apiGet<MemorisationProgress>("/api/memorise/progress", signal),
};
