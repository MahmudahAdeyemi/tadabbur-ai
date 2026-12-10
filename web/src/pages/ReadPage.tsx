import { useEffect, useState, type FormEvent } from "react";
import { getVerseStudy } from "../api/verses";
import { VerseCard } from "../components/VerseCard";
import type { VerseStudy } from "../types/quran";

type LoadState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "ready"; verse: VerseStudy };

export function ReadPage() {
  const [verseKey, setVerseKey] = useState("2:286");
  const [input, setInput] = useState("2:286");
  const [state, setState] = useState<LoadState>({ status: "loading" });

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
    setVerseKey(trimmed);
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
      {state.status === "ready" && <VerseCard verse={state.verse} />}
    </>
  );
}
