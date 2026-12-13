import { useState } from "react";
import { Link } from "react-router";
import { bookmarksApi } from "../api/revision";
import { useLoad } from "../hooks/useLoad";
import { formatDateTime } from "../lib/format";

/** Every verse the user bookmarked, newest first. */
export function BookmarksPage() {
  const { state, setState } = useLoad((signal) => bookmarksApi.list(signal));
  const [error, setError] = useState<string | null>(null);

  async function remove(verseKey: string) {
    if (state.status !== "ready") return;
    const before = state.data;
    setState({ status: "ready", data: before.filter((b) => b.verseKey !== verseKey) });
    setError(null);
    try {
      await bookmarksApi.remove(verseKey);
    } catch (err) {
      setState({ status: "ready", data: before });
      setError(err instanceof Error ? err.message : "Could not remove the bookmark.");
    }
  }

  return (
    <>
      <p className="eyebrow">Bookmarks</p>
      <h1>Saved verses</h1>
      <p className="muted">Tap ☆ Bookmark on any verse while reading or revising to save it here.</p>

      {state.status === "loading" && <p className="muted">Loading…</p>}
      {state.status === "error" && <p className="error">{state.message}</p>}
      {error && <p className="error" role="alert">{error}</p>}

      {state.status === "ready" && state.data.length === 0 && (
        <div className="card">
          <p>No bookmarks yet.</p>
          <Link to="/app/read" className="btn btn--secondary">Open the reader</Link>
        </div>
      )}

      {state.status === "ready" && state.data.length > 0 && (
        <ul className="bookmark-list">
          {state.data.map((b) => (
            <li key={b.verseKey} className="card bookmark-item">
              <div>
                <h3>{b.surahName} {b.verseKey}</h3>
                <p className="muted small">Page {b.page} · saved {formatDateTime(b.createdAt)}</p>
                {b.note && <p className="small">{b.note}</p>}
              </div>
              <div className="bookmark-item__actions">
                <Link to={`/app/read/${b.surah}?verse=${b.verse}`} className="btn btn--small btn--secondary">Open in reader</Link>
                <Link to={`/app/revise/${b.page}`} className="btn btn--small btn--secondary">Revise page {b.page}</Link>
                <button type="button" className="btn btn--small btn--ghost" onClick={() => void remove(b.verseKey)}>Remove</button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
