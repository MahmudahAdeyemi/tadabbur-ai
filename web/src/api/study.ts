import type { Explanation, Reflection, ReflectionPrompts, TopicStudy, TopicSuggestion } from "../types/study";
import { apiGet, apiPost, apiRequest } from "./client";

export const studyApi = {
  /** Explains a verse from its tafsir, or answers a question about it. */
  explain: (verseKey: string, question?: string) =>
    apiPost<Explanation>("/api/study/explain", { verseKey, question: question ?? null }),

  reflectionPrompts: (from: string, to: string, signal?: AbortSignal) =>
    apiGet<ReflectionPrompts>(
      `/api/study/reflection-prompts?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`,
      signal,
    ),

  topicSuggestions: (signal?: AbortSignal) => apiGet<TopicSuggestion[]>("/api/study/topics", signal),

  /** Verses on a topic with their tafsir, plus study notes built only from them. */
  topic: (topic: string) => apiPost<TopicStudy>("/api/study/topic", { topic }),
};

export const reflectionsApi = {
  list: (signal?: AbortSignal) => apiGet<Reflection[]>("/api/reflections", signal),
  remove: (id: string) => apiRequest<void>(`/api/reflections/${id}`, { method: "DELETE" }),
};
