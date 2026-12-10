import type { VerseStudy } from "../types/quran";
import { apiGet } from "./client";

/** Arabic, translation and tafsir for one verse, e.g. getVerseStudy("2:286"). */
export function getVerseStudy(verseKey: string, signal?: AbortSignal): Promise<VerseStudy> {
  return apiGet<VerseStudy>(`/api/verses/${encodeURIComponent(verseKey)}`, signal);
}
