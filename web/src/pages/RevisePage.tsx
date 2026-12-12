import { Link, Navigate } from "react-router";
import { revisionApi } from "../api/revision";
import { FlashMessage } from "../components/FlashMessage";
import { JuzMap } from "../components/JuzMap";
import { ProgressBar } from "../components/ProgressBar";
import { useLoad } from "../hooks/useLoad";
import type { RevisionOverview, RevisionQueueItem } from "../types/revision";

/** Today's muraja'ah: the pages due, what's done, and how each juz is holding up. */
export function RevisePage() {
  const { state, reload } = useLoad((signal) => revisionApi.overview(signal));

  if (state.status === "loading") return <p className="muted">Loading your revision…</p>;
  if (state.status === "error") {
    return (
      <div className="card">
        <p className="error">{state.message}</p>
        <button className="btn btn--secondary" onClick={reload}>Try again</button>
      </div>
    );
  }

  const o = state.data;
  if (!o.hasProfile) return <Navigate to="/app/hifz/setup" replace />;

  return (
    <>
      <FlashMessage />
      <p className="eyebrow">Muraja'ah</p>
      <h1>Today's revision</h1>
      <p className="muted">
        {o.dailyMinutes} minutes a day · {o.pagesPerDay} {o.pagesPerDay === 1 ? "page" : "pages"} · {o.memorisedPages} pages in your hifz ·{" "}
        <Link to="/app/hifz/setup">Change</Link>
      </p>

      <TodayCard overview={o} />

      <section className="card">
        <h2 className="small-heading">Strength by juz</h2>
        <p className="muted small">Based on how you rated each page the last time you revised it.</p>
        <JuzMap juz={o.juz} />
      </section>
    </>
  );
}

export function TodayCard({ overview: o, compact = false }: { overview: RevisionOverview; compact?: boolean }) {
  const total = o.today.length + o.doneToday.length;
  const next = o.today[0];
  const extraDue = Math.max(0, o.dueCount - o.today.length);

  return (
    <section className="card card--primary revise-today">
      <p className="eyebrow">Revision today</p>
      {next ? (
        <>
          <h2>{o.today.length} {o.today.length === 1 ? "page" : "pages"} to revise · about {Math.ceil(o.today.length * 2)} min</h2>
          <ProgressBar value={(o.doneToday.length * 100) / Math.max(total, 1)} label="Pages revised today" />
          <p className="small">{o.doneToday.length} of {total} done</p>
          <div className="revise-actions">
            <Link to={`/app/revise/${next.page}`} className="btn">{o.doneToday.length ? "Continue" : "Start revising"}</Link>
            <Link to="/app/listen" className="btn btn--secondary">▶ Listen instead</Link>
          </div>
          {!compact && <QueueList items={o.today} />}
          {extraDue > 0 && (
            <p className="muted small">
              {extraDue} more {extraDue === 1 ? "page is" : "pages are"} due but won't fit in today's time. They'll come up first in the next days.
            </p>
          )}
        </>
      ) : total > 0 ? (
        <>
          <h2>Done for today ✓</h2>
          <p className="muted">You revised {o.doneToday.length} {o.doneToday.length === 1 ? "page" : "pages"}. May Allah preserve it in your heart.</p>
          <div className="revise-actions">
            <Link to="/app/listen" className="btn btn--secondary">▶ Listen to today's pages again</Link>
          </div>
        </>
      ) : (
        <>
          <h2>Nothing due today</h2>
          <p className="muted">Your next pages come up soon. You can listen, or memorise something new.</p>
          <div className="revise-actions">
            <Link to="/app/memorise" className="btn btn--secondary">Memorise new verses</Link>
          </div>
        </>
      )}
      {!compact && o.doneToday.length > 0 && next && (
        <details className="small">
          <summary>Done today ({o.doneToday.length})</summary>
          <QueueList items={o.doneToday} done />
        </details>
      )}
    </section>
  );
}

function QueueList({ items, done = false }: { items: RevisionQueueItem[]; done?: boolean }) {
  return (
    <ol className="queue">
      {items.map((p) => (
        <li key={p.page}>
          <Link to={`/app/revise/${p.page}`} className="queue__item">
            <span className="queue__page">Page {p.page}</span>
            <span className="queue__detail">
              {p.surahs} · {p.firstVerseKey}–{p.lastVerseKey} · Juz {p.juz}
            </span>
            <span className="queue__tags">
              {done && p.lastRating && <span className={`rating rating--${p.lastRating.toLowerCase()}`}>{p.lastRating}</span>}
              {!done && p.lastRating === "Weak" && <span className="rating rating--weak">Was weak</span>}
              {!done && p.daysOverdue > 0 && <span className="badge badge--amber">{p.daysOverdue}d overdue</span>}
              {!done && p.firstTime && <span className="badge">First time</span>}
            </span>
          </Link>
        </li>
      ))}
    </ol>
  );
}
