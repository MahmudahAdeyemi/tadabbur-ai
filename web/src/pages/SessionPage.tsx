import { useEffect, useState } from "react";
import { Link, Navigate } from "react-router";
import { ApiError } from "../api/client";
import { planApi } from "../api/plan";
import { studyApi } from "../api/study";
import { PassageVerseCard } from "../components/PassageVerseCard";
import { useLoad } from "../hooks/useLoad";
import type { CompleteSessionResult } from "../types/plan";
import type { ReflectionPrompts } from "../types/study";

const MAX_REFLECTION = 4000;

/** The daily session: read → understand (Explain) → reflect → complete. */
export function SessionPage() {
  const { state } = useLoad(async (signal) => {
    try {
      return await planApi.today(signal);
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) return null; // no plan yet
      throw err;
    }
  });
  const [done, setDone] = useState<CompleteSessionResult | null>(null);

  if (state.status === "loading") return <p className="muted">Loading today's verses…</p>;
  if (state.status === "error") return <p className="error">{state.message}</p>;
  if (done) return <SessionComplete result={done} />;
  if (!state.data) return <Navigate to="/app/onboarding" replace />;

  const { plan, verses } = state.data;
  const portion = plan.currentPortion;
  if (!portion) return <Navigate to="/app" replace />;

  return (
    <>
      <p className="eyebrow">Today's session</p>
      <h1>{portion.label}</h1>
      <p className="muted">
        {portion.verseCount} verses · about {portion.estimatedMinutes} min
        {verses[0]?.translation && <> · Translation: {verses[0].translation.sourceName}</>}
      </p>

      <ol className="steps">
        <li>Read</li>
        <li>Understand: tap <em>Explain this verse</em></li>
        <li>Reflect</li>
      </ol>

      <section className="passage">
        {verses.map((v) => <PassageVerseCard key={v.verseKey} verse={v} />)}
      </section>

      <ReflectAndComplete from={portion.startVerseKey} to={portion.endVerseKey} onDone={setDone} />
    </>
  );
}

function ReflectAndComplete({ from, to, onDone }: { from: string; to: string; onDone: (r: CompleteSessionResult) => void }) {
  const [prompts, setPrompts] = useState<ReflectionPrompts | null>(null);
  const [chosen, setChosen] = useState<string | null>(null);
  const [text, setText] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    studyApi
      .reflectionPrompts(from, to, controller.signal)
      .then((p) => {
        setPrompts(p);
        setChosen(p.prompts[0] ?? null);
      })
      .catch(() => {
        // Reflection still works without suggested questions.
      });
    return () => controller.abort();
  }, [from, to]);

  async function complete() {
    setBusy(true);
    setError(null);
    try {
      const reflection = text.trim() ? { text: text.trim(), prompt: chosen } : null;
      onDone(await planApi.complete(reflection));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not complete the session.");
      setBusy(false);
    }
  }

  return (
    <section className="card reflect">
      <h2>Reflect</h2>
      <p className="muted small">Your reflection is private. Only you can see it, and it is never sent to the AI.</p>

      {prompts ? (
        <div className="prompt-list" role="radiogroup" aria-label="Reflection questions">
          {prompts.prompts.map((p) => (
            <button
              key={p}
              type="button"
              role="radio"
              aria-checked={chosen === p}
              className={chosen === p ? "prompt prompt--selected" : "prompt"}
              onClick={() => setChosen(p)}
            >
              {p}
            </button>
          ))}
        </div>
      ) : (
        <p className="muted small">Preparing reflection questions…</p>
      )}

      <label htmlFor="reflection" className="sr-only">Your reflection</label>
      <textarea
        id="reflection"
        rows={5}
        maxLength={MAX_REFLECTION}
        placeholder="Write a few lines… (optional)"
        value={text}
        onChange={(e) => setText(e.target.value)}
      />

      {error && <p className="error small" role="alert">{error}</p>}

      <button type="button" className="btn btn--full" onClick={complete} disabled={busy}>
        {busy ? "Saving…" : text.trim() ? "Save reflection & complete session" : "Complete session"}
      </button>
    </section>
  );
}

function SessionComplete({ result }: { result: CompleteSessionResult }) {
  const next = result.plan.currentPortion;
  return (
    <section className="card card--primary center session-done">
      <p className="session-done__icon" aria-hidden>✓</p>
      <h1>Session done. See you tomorrow, in sha Allah.</h1>
      <p className="muted">
        You read {result.completedPortion.label}
        {result.reflectionSaved && " and saved a reflection"}.
      </p>
      {next && <p className="muted small">Tomorrow: {next.label}</p>}
      <div className="landing__actions" style={{ justifyContent: "center" }}>
        <Link to="/app" className="btn">Back to home</Link>
        {result.reflectionSaved && <Link to="/app/reflections" className="btn btn--secondary">View my reflections</Link>}
      </div>
    </section>
  );
}
