import { Link, Navigate } from "react-router";
import { memoriseApi } from "../api/memorise";
import { planApi } from "../api/plan";
import { ProgressBar } from "../components/ProgressBar";
import { useLoad, type LoadState } from "../hooks/useLoad";
import type { MemorisationProgress } from "../types/memorise";
import { formatDate, goalLabels } from "../lib/format";

export function DashboardPage() {
  const { state, reload } = useLoad((signal) => planApi.get(signal));
  const { state: memorise } = useLoad((signal) => memoriseApi.progress(signal));

  if (state.status === "loading") return <p className="muted">Loading…</p>;
  if (state.status === "error") {
    return (
      <div className="card">
        <p className="error">{state.message}</p>
        <button className="btn btn--secondary" onClick={reload}>Try again</button>
      </div>
    );
  }

  const plan = state.data;
  if (!plan) return <Navigate to="/app/onboarding" replace />;

  const portion = plan.currentPortion;

  return (
    <>
      <h1>Assalamu alaikum</h1>
      <p className="muted">Your goal: {goalLabels[plan.goal].title}</p>

      {plan.missedDays > 0 && !plan.completedToday && (
        <p className="notice">
          You missed {plan.missedDays === 1 ? "yesterday" : `${plan.missedDays} days`}. No problem.
          Your plan simply continues from where you stopped.
        </p>
      )}

      <section className="card-grid">
        <article className="card card--primary">
          <p className="eyebrow">Today's session</p>
          {plan.isFinished ? (
            <>
              <h2>You've read the whole Quran. Alhamdulillah!</h2>
              <Link to="/app/onboarding" className="btn">Start a new plan</Link>
            </>
          ) : plan.completedToday ? (
            <>
              <h2>Done for today ✓</h2>
              <p className="muted">Next up: {portion?.label}. See you tomorrow, in sha Allah.</p>
              <Link to="/app/session" className="btn btn--secondary">Read ahead anyway</Link>
            </>
          ) : (
            <>
              <h2>{portion?.label}</h2>
              <p className="muted">
                {portion?.verseCount} verses · about {portion?.estimatedMinutes} min
              </p>
              <Link to="/app/session" className="btn">Start</Link>
            </>
          )}
        </article>

        <article className="card">
          <p className="eyebrow">Your progress</p>
          <p className="stat">
            <strong>{plan.sessionsCompleted}</strong> {plan.sessionsCompleted === 1 ? "session" : "sessions"} completed ·{" "}
            <strong>{plan.versesRead.toLocaleString()}</strong> of {plan.totalVerses.toLocaleString()} verses
          </p>
          <ProgressBar value={plan.versesRead * 100 / plan.totalVerses} label="Verses read" />
          {plan.goal === "CompleteQuran" && !plan.isFinished && (
            <p className="muted small">At one session a day, you'll finish around {formatDate(plan.projectedFinishDate)}.</p>
          )}
        </article>

        <Link to="/app/topics" className="card card--link card--feature">
          <p className="eyebrow">Topic Study · Khutbah Prep</p>
          <h3>Prepare a talk or study a theme</h3>
          <p className="muted small">Verses on any topic, with their tafsir and an outline.</p>
        </Link>

        <MemoriseCard state={memorise} />

        <div className="card-row">
          <Link to="/app/reflections" className="card card--link">
            <h3>My reflections</h3>
            <p className="muted small">Your private journal</p>
          </Link>
          <Link to="/app/read" className="card card--link">
            <h3>Free reading</h3>
            <p className="muted small">Open any verse</p>
          </Link>
        </div>

        <p className="small center">
          <Link to="/app/onboarding">Change my plan</Link>
        </p>
      </section>
    </>
  );
}

function MemoriseCard({ state }: { state: LoadState<MemorisationProgress> }) {
  const p = state.status === "ready" ? state.data : null;
  const to = p?.lastSurah ? `/app/memorise?surah=${p.lastSurah}&from=${Math.max(1, (p.nextVerse ?? 1) - ((p.nextVerse ?? 1) - 1) % 20)}` : "/app/memorise";
  return (
    <Link to={to} className="card card--link">
      <p className="eyebrow">Memorise</p>
      {p?.lastSurahName ? (
        <>
          <h3>Continue: {p.lastSurahName}{p.nextVerse ? `, verse ${p.nextVerse}` : " ✓"}</h3>
          <p className="muted small">{p.totalMemorised} {p.totalMemorised === 1 ? "verse" : "verses"} memorised so far</p>
        </>
      ) : (
        <>
          <h3>Start memorising</h3>
          <p className="muted small">Listen, practise and track the verses you know by heart.</p>
        </>
      )}
    </Link>
  );
}
