import { useState } from "react";
import { Link } from "react-router";
import { reflectionsApi } from "../api/study";
import { useLoad } from "../hooks/useLoad";
import { formatDateTime } from "../lib/format";

export function JournalPage() {
  const { state, setState } = useLoad((signal) => reflectionsApi.list(signal));
  const [error, setError] = useState<string | null>(null);

  async function remove(id: string) {
    if (!window.confirm("Delete this reflection? This can't be undone.")) return;
    setError(null);
    try {
      await reflectionsApi.remove(id);
      if (state.status === "ready") {
        setState({ status: "ready", data: state.data.filter((r) => r.id !== id) });
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not delete the reflection.");
    }
  }

  return (
    <>
      <h1>My reflections</h1>
      <p className="muted">Private to you.</p>
      {error && <p className="error" role="alert">{error}</p>}

      {state.status === "loading" && <p className="muted">Loading…</p>}
      {state.status === "error" && <p className="error">{state.message}</p>}
      {state.status === "ready" && state.data.length === 0 && (
        <div className="card center">
          <p>No reflections yet.</p>
          <p className="muted small">Finish a session and write a few lines. They'll appear here.</p>
          <Link to="/app/session" className="btn">Go to today's session</Link>
        </div>
      )}

      {state.status === "ready" && state.data.length > 0 && (
        <section className="card-grid">
          {state.data.map((r) => (
            <article key={r.id} className="card reflection">
              <header className="reflection__header">
                <Link to={`/app/read?verse=${encodeURIComponent(r.startVerseKey)}`} className="reflection__passage">
                  {r.passageLabel}
                </Link>
                <span className="muted small">{formatDateTime(r.createdAt)}</span>
              </header>
              {r.prompt && <p className="reflection__prompt">{r.prompt}</p>}
              <p className="reflection__text">{r.text}</p>
              <button className="btn btn--ghost btn--small" onClick={() => remove(r.id)}>Delete</button>
            </article>
          ))}
        </section>
      )}
    </>
  );
}
