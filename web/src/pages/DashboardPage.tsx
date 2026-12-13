import { Link } from "react-router";
import { memoriseApi } from "../api/memorise";
import { planApi } from "../api/plan";
import { revisionApi } from "../api/revision";
import { JuzMap } from "../components/JuzMap";
import { useAuth } from "../auth/AuthContext";
import { TodayCard } from "./RevisePage";
import type { Plan } from "../types/plan";
import type { RevisionOverview } from "../types/revision";
import { ProgressBar } from "../components/ProgressBar";
import { useLoad, type LoadState } from "../hooks/useLoad";
import type { MemorisationProgress } from "../types/memorise";
import { formatDate, goalLabels } from "../lib/format";

export function DashboardPage() {
  const { user } = useAuth();
  const { state, reload } = useLoad((signal) => planApi.get(signal));
  const { state: revision, reload: reloadRevision } = useLoad((signal) => revisionApi.overview(signal));
  const { state: memorise } = useLoad((signal) => memoriseApi.progress(signal));

  if (state.status === "loading" || revision.status === "loading") return <p className="muted">Loading…</p>;
  if (state.status === "error" || revision.status === "error") {
    return (
      <div className="card">
        <p className="error">{state.status === "error" ? state.message : revision.status === "error" ? revision.message : ""}</p>
        <button className="btn btn--secondary" onClick={() => { reload(); reloadRevision(); }}>Try again</button>
      </div>
    );
  }

  const plan = state.data;
  const hifz = revision.data;

  return (
    <>
      <h1>Assalamu alaikum</h1>
      {user?.isDemo && hifz.hasProfile && (
        <p className="notice small">
          This demo account comes with a sample hifz (Juz 29 and 30) and a few days of past revision, so you can see how it works.
          You can change it any time.
        </p>
      )}

      <section className="card-grid">
        {hifz.hasProfile ? (
          <>
            <TodayCard overview={hifz} compact />
            <Link to="/app/revise" className="card card--link">
              <p className="eyebrow">Your hifz</p>
              <h3>{hifz.memorisedPages} pages · strength by juz</h3>
              <JuzMap juz={hifz.juz} />
            </Link>
          </>
        ) : (
          <article className="card card--primary">
            <p className="eyebrow">Hifz revision</p>
            <h2>Keep what you've memorised</h2>
            <p className="muted">
              Tell us which juz or surahs you know and how many minutes you have. Each day you get a few pages to
              revise, and the pages you find hard come back sooner.
            </p>
            <Link to="/app/hifz/setup" className="btn">Set up my revision</Link>
          </article>
        )}

        <MemoriseCard state={memorise} hifz={hifz} />

        <ReadingCard plan={plan} />

        <Link to="/app/topics" className="card card--link card--feature">
          <p className="eyebrow">Topic Study · Khutbah Prep</p>
          <h3>Prepare a talk or study a theme</h3>
          <p className="muted small">Verses on any topic, with their tafsir and an outline.</p>
        </Link>

        <div className="card-row">
          <Link to="/app/bookmarks" className="card card--link">
            <h3>Bookmarks</h3>
            <p className="muted small">Verses you saved</p>
          </Link>
          <Link to="/app/reflections" className="card card--link">
            <h3>My reflections</h3>
            <p className="muted small">Your private journal</p>
          </Link>
          <Link to="/app/read" className="card card--link">
            <h3>Read the Quran</h3>
            <p className="muted small">All 114 surahs, with recitation</p>
          </Link>
        </div>
      </section>
    </>
  );
}

function ReadingCard({ plan }: { plan: Plan | null }) {
  if (!plan) {
    return (
      <Link to="/app/onboarding" className="card card--link">
        <p className="eyebrow">Daily reading</p>
        <h3>Read and understand a little every day</h3>
        <p className="muted small">A short daily portion with explanations from tafsir. Set up a plan.</p>
      </Link>
    );
  }

  const portion = plan.currentPortion;
  return (
    <article className="card">
      <p className="eyebrow">Daily reading · {goalLabels[plan.goal].title}</p>
      {plan.isFinished ? (
        <>
          <h3>You've read the whole Quran. Alhamdulillah!</h3>
          <Link to="/app/onboarding" className="btn btn--secondary">Start a new plan</Link>
        </>
      ) : plan.completedToday ? (
        <>
          <h3>Done for today ✓</h3>
          <p className="muted small">Next up: {portion?.label}.</p>
        </>
      ) : (
        <>
          <h3>{portion?.label}</h3>
          <p className="muted small">
            {portion?.verseCount} verses · about {portion?.estimatedMinutes} min
            {plan.missedDays > 0 && <> · continues from where you stopped</>}
          </p>
          <Link to="/app/session" className="btn btn--secondary">Read today's portion</Link>
        </>
      )}
      <ProgressBar value={plan.versesRead * 100 / plan.totalVerses} label="Verses read" />
      <p className="muted small">
        {plan.versesRead.toLocaleString()} of {plan.totalVerses.toLocaleString()} verses
        {plan.goal === "CompleteQuran" && !plan.isFinished && <> · finish around {formatDate(plan.projectedFinishDate)}</>}
        {" · "}<Link to="/app/onboarding">Change plan</Link>
      </p>
    </article>
  );
}

function MemoriseCard({ state, hifz }: { state: LoadState<MemorisationProgress>; hifz: RevisionOverview }) {
  const p = state.status === "ready" ? state.data : null;
  const to = p?.lastSurah ? `/app/memorise?surah=${p.lastSurah}&from=${Math.max(1, (p.nextVerse ?? 1) - ((p.nextVerse ?? 1) - 1) % 20)}` : "/app/memorise";
  return (
    <Link to={to} className="card card--link">
      <p className="eyebrow">Memorise</p>
      {p?.lastSurahName ? (
        <>
          <h3>Continue: {p.lastSurahName}{p.nextVerse ? `, verse ${p.nextVerse}` : " ✓"}</h3>
          <p className="muted small">
            {p.totalMemorised} {p.totalMemorised === 1 ? "verse" : "verses"} memorised so far
            {hifz.hasProfile && <> · today's target: {hifz.newVersesPerDay} new verses</>}
          </p>
        </>
      ) : (
        <>
          <h3>Memorise something new</h3>
          <p className="muted small">
            Listen, practise and mark verses you know{hifz.hasProfile ? ` (about ${hifz.newVersesPerDay} a day fits your time)` : ""}. They join your revision the next day.
          </p>
        </>
      )}
    </Link>
  );
}
