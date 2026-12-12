import type { Bookmark, RateResult, RevisionOverview, RevisionPageData, RevisionRating } from "../types/revision";
import { apiGet, apiPost, apiRequest } from "./client";

export const revisionApi = {
  overview: (signal?: AbortSignal) => apiGet<RevisionOverview>("/api/revision", signal),

  setHifz: (dailyMinutes: number, juz: number[], surahs: number[], pages: number[]) =>
    apiRequest<RevisionOverview>("/api/revision/hifz", { method: "PUT", body: { dailyMinutes, juz, surahs, pages } }),

  page: (page: number, signal?: AbortSignal) => apiGet<RevisionPageData>(`/api/revision/pages/${page}`, signal),

  rate: (page: number, rating: RevisionRating) => apiPost<RateResult>(`/api/revision/pages/${page}/rate`, { rating }),
};

export const bookmarksApi = {
  list: (signal?: AbortSignal) => apiGet<Bookmark[]>("/api/bookmarks", signal),

  add: (verseKey: string, note?: string) => apiPost<Bookmark>("/api/bookmarks", { verseKey, note: note ?? null }),

  remove: (verseKey: string) => apiRequest<void>(`/api/bookmarks/${encodeURIComponent(verseKey)}`, { method: "DELETE" }),
};
