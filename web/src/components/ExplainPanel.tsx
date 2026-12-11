import { useState, type FormEvent } from "react";
import { studyApi } from "../api/study";
import type { Explanation } from "../types/study";

const MAX_QUESTION = 300;

interface ExplainPanelProps {
  verseKey: string;
}

/** "Explain this verse" plus follow-up questions, always based on the verse's tafsir. */
export function ExplainPanel({ verseKey }: ExplainPanelProps) {
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [answers, setAnswers] = useState<Explanation[]>([]);
  const [question, setQuestion] = useState("");

  async function ask(q?: string) {
    setBusy(true);
    setError(null);
    try {
      const result = await studyApi.explain(verseKey, q);
      setAnswers((prev) => [...prev, result]);
      setQuestion("");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not get an explanation.");
    } finally {
      setBusy(false);
    }
  }

  function handleOpen() {
    setOpen(true);
    if (answers.length === 0) void ask();
  }

  function handleQuestion(e: FormEvent) {
    e.preventDefault();
    const q = question.trim();
    if (q) void ask(q);
  }

  if (!open) {
    return (
      <button type="button" className="btn btn--small btn--secondary" onClick={handleOpen}>
        Explain this verse
      </button>
    );
  }

  return (
    <section className="explain" aria-live="polite">
      {answers.map((a, i) => (
        <article key={i} className={a.isRulingRequest ? "explain__answer explain__answer--ruling" : "explain__answer"}>
          {a.question && <p className="explain__question">“{a.question}”</p>}
          <p>{a.explanation}</p>
          {a.keyPoints.length > 0 && (
            <ul className="explain__points">
              {a.keyPoints.map((p) => <li key={p}>{p}</li>)}
            </ul>
          )}
          {a.answeredFromSources && !a.isRulingRequest && (
            <p className="source">Based on: {a.tafsirSource}</p>
          )}
        </article>
      ))}

      {busy && <p className="muted small">Reading the tafsir…</p>}
      {error && <p className="error small" role="alert">{error}</p>}

      {answers.length > 0 && !busy && (
        <form className="explain__ask" onSubmit={handleQuestion}>
          <input
            aria-label={`Ask a question about verse ${verseKey}`}
            placeholder="Ask a question about this verse…"
            value={question}
            maxLength={MAX_QUESTION}
            onChange={(e) => setQuestion(e.target.value)}
          />
          <button type="submit" className="btn btn--small" disabled={!question.trim()}>Ask</button>
        </form>
      )}

      <p className="disclaimer">
        AI summary based only on the tafsir named above. It doesn't give religious rulings; for those, please ask a qualified scholar.
      </p>
    </section>
  );
}
