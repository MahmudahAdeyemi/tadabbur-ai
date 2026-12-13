import type { LastRead, ReaderChunk, SurahListItem } from "../types/reader";
import { apiGet } from "./client";

export const readerApi = {
  surahs: (signal?: AbortSignal) => apiGet<SurahListItem[]>("/api/reader/surahs", signal),

  chunk: (surah: number, from?: number, signal?: AbortSignal) =>
    apiGet<ReaderChunk>(`/api/reader/${surah}${from ? `?from=${from}` : ""}`, signal),
};

// "Continue reading" is a small per-browser convenience, so it lives in localStorage.
const LAST_READ_KEY = "tadabbur.lastRead";

export function loadLastRead(): LastRead | null {
  try {
    const raw = localStorage.getItem(LAST_READ_KEY);
    return raw ? (JSON.parse(raw) as LastRead) : null;
  } catch {
    return null;
  }
}

export function saveLastRead(value: LastRead) {
  try {
    localStorage.setItem(LAST_READ_KEY, JSON.stringify(value));
  } catch {
    /* storage can be full or blocked; reading still works */
  }
}

export function clearLastRead() {
  try {
    localStorage.removeItem(LAST_READ_KEY);
  } catch {
    /* ignore */
  }
}
