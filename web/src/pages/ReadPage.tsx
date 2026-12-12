import { useEffect, useState, type FormEvent } from "react";
import { useSearchParams } from "react-router";
import { memoriseApi } from "../api/memorise";
import { getVerseStudy } from "../api/verses";
import { BookmarkButton } from "../components/BookmarkButton";
import { ExplainPanel } from "../components/ExplainPanel";
import { VerseCard } from "../components/VerseCard";
import { useBookmarks } from "../hooks/useBookmarks";
import { useLoad } from "../hooks/useLoad";
import type { VerseStudy } from "../types/quran";
import type { SurahSummary } from "../types/memorise";

type LoadState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "ready"; verse: VerseStudy };

/** Free reading: open any verse, with its tafsir and the Explain button. */
export function ReadPage() {
  const [params, setParams] = useSearchParams();
  const verseKey = params.get("verse") ?? "2:286";
  const [input, setInput] = useState(verseKey);
  const [state, setState] = useState<LoadState>({ status: "loading" });
  const bookmarks = useBookmarks();
  const { state: surahs } = useLoad((signal) => memoriseApi.surahs(signal));
  const neighbours = surahs.status === "ready" ? adjacentVerses(verseKey, surahs.data) : { prev: null, next: null };

  useEffect(() => {
    const controller = new AbortController();

    getVerseStudy(verseKey, controller.signal)
      .then((verse) => setState({ status: "ready", verse }))
      .catch((err: unknown) => {
        if (controller.signal.aborted) return;
        setState({ status: "error", message: err instanceof Error ? err.message : "Something went wrong." });
      });

    return () => controller.abort();
  }, [verseKey]);

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = input.trim();
    if (!trimmed || trimmed === verseKey) return;
    setState({ status: "loading" });
    setParams({ verse: trimmed });
  }

  function open(key: string) {
    setInput(key);
    setState({ status: "loading" });
    setParams({ verse: key });
  }

  return (
    <>
      <h1>Read</h1>
      <form className="verse-search" onSubmit={handleSubmit}>
        <label htmlFor="verse-key">Verse</label>
        <input id="verse-key" value={input} onChange={(e) => setInput(e.target.value)} placeholder="e.g. 2:286" />
        <button type="submit" className="btn">Open</button>
      </form>

      {state.status === "loading" && <p className="muted">Loading…</p>}
      {state.status === "error" && <p className="error">{state.message}</p>}
      {state.status === "ready" && (
        <>
          <VerseCard
            verse={state.verse}
            actions={<BookmarkButton verseKey={state.verse.verseKey} bookmarked={bookmarks.keys.has(state.verse.verseKey)} onToggle={bookmarks.toggle} />}
          />
          {bookmarks.error && <p className="error small">{bookmarks.error}</p>}
          <nav className="memorise-pager">
            {neighbours.prev ? <button type="button" className="btn btn--secondary" onClick={() => open(neighbours.prev!)}>← {neighbours.prev}</button> : <span />}
            {neighbours.next ? <button type="button" className="btn btn--secondary" onClick={() => open(neighbours.next!)}>{neighbours.next} →</button> : <span />}
          </nav>
          <div className="read__explain">
            {/* key resets the panel when another verse is opened */}
            <ExplainPanel key={state.verse.verseKey} verseKey={state.verse.verseKey} />
          </div>
        </>
      )}
    </>
  );
}

/** The verse before and after, crossing into the previous/next surah. */
function adjacentVerses(key: string, surahs: SurahSummary[]): { prev: string | null; next: string | null } {
  const [s, v] = key.split(":").map(Number);
  const surah = surahs[s - 1];
  if (!surah || !(v >= 1 && v <= surah.verseCount)) return { prev: null, next: null };
  const prev = v > 1 ? `${s}:${v - 1}` : s > 1 ? `${s - 1}:${surahs[s - 2].verseCount}` : null;
  const next = v < surah.verseCount ? `${s}:${v + 1}` : s < surahs.length ? `${s + 1}:1` : null;
  return { prev, next };
}
