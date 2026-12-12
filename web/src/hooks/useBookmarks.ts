import { useCallback, useEffect, useState } from "react";
import { bookmarksApi } from "../api/revision";

/** The set of bookmarked verse keys, with a toggle that saves straight away (and undoes on failure). */
export function useBookmarks() {
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    bookmarksApi.list(controller.signal)
      .then((list) => setKeys(new Set(list.map((b) => b.verseKey))))
      .catch(() => { /* bookmarks are optional on these pages; the button still works */ });
    return () => controller.abort();
  }, []);

  const toggle = useCallback(async (verseKey: string) => {
    setError(null);
    const had = keys.has(verseKey);
    const flip = (on: boolean) => setKeys((prev) => {
      const next = new Set(prev);
      if (on) next.add(verseKey); else next.delete(verseKey);
      return next;
    });
    flip(!had);
    try {
      if (had) await bookmarksApi.remove(verseKey);
      else await bookmarksApi.add(verseKey);
    } catch (err) {
      flip(had);
      setError(err instanceof Error ? err.message : "Could not save the bookmark.");
    }
  }, [keys]);

  return { keys, toggle, error };
}
