import { useMemo, useState } from "react";
import { Link, useNavigate } from "react-router";
import { memoriseApi } from "../api/memorise";
import { revisionApi } from "../api/revision";
import { useLoad } from "../hooks/useLoad";
import { DAILY_MINUTES, type RevisionOverview } from "../types/revision";

const MINUTE_HINTS: Record<number, string> = {
  5: "A page or two. Good for very busy days.",
  10: "About 5 pages.",
  20: "About 10 pages (half a juz).",
  30: "About 15 pages.",
  45: "About 22 pages (a juz a day).",
  60: "About 30 pages.",
};

/** Tell the app what you've memorised and how much time you have; it builds the revision cycle. */
export function HifzSetupPage() {
  const { state: overview } = useLoad((signal) => revisionApi.overview(signal));
  if (overview.status === "loading") return <p className="muted">Loading…</p>;
  if (overview.status === "error") return <p className="error">{overview.message}</p>;
  return <HifzForm overview={overview.data} />;
}

/** Starts from what's already saved: whole juz become juz ticks, the rest stay as pages. */
function initialSelection(o: RevisionOverview) {
  if (!o.hasProfile) return { minutes: 10, juz: new Set<number>(), otherPages: [] as number[] };
  const full = o.juz.filter((j) => j.memorisedPages === j.totalPages).map((j) => j.juz);
  const inFull = (p: number) => o.juz.some((j) => full.includes(j.juz) && p >= j.firstPage && p <= j.lastPage);
  return { minutes: o.dailyMinutes, juz: new Set(full), otherPages: o.pages.filter((p) => !inFull(p)) };
}

function HifzForm({ overview }: { overview: RevisionOverview }) {
  const navigate = useNavigate();
  const { state: surahs } = useLoad((signal) => memoriseApi.surahs(signal));
  const [initial] = useState(() => initialSelection(overview));

  const [minutes, setMinutes] = useState(initial.minutes);
  const [juz, setJuz] = useState<Set<number>>(initial.juz);
  const [surahList, setSurahList] = useState<number[]>([]);
  const [otherPages, setOtherPages] = useState<number[]>(initial.otherPages);
  const [surahToAdd, setSurahToAdd] = useState(67);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const estimatedPages = useMemo(() => {
    const pages = new Set(otherPages);
    for (const j of overview.juz) if (juz.has(j.juz)) for (let p = j.firstPage; p <= j.lastPage; p++) pages.add(p);
    return pages.size;
  }, [juz, overview.juz, otherPages]);

  const nothingChosen = juz.size === 0 && surahList.length === 0 && otherPages.length === 0;

  function toggleJuz(n: number) {
    setJuz((prev) => {
      const next = new Set(prev);
      if (next.has(n)) next.delete(n); else next.add(n);
      return next;
    });
  }

  function addSurah() {
    setSurahList((prev) => (prev.includes(surahToAdd) ? prev : [...prev, surahToAdd]));
  }

  async function save() {
    setSaving(true);
    setError(null);
    try {
      await revisionApi.setHifz(minutes, [...juz].sort((a, b) => a - b), surahList, otherPages);
      navigate("/app/revise", { replace: true });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not save. Please try again.");
      setSaving(false);
    }
  }

  return (
    <div className="hifz-setup">
      <p className="eyebrow">Hifz revision</p>
      <h1>What have you memorised?</h1>
      <p className="muted">
        Choose the juz and surahs you know by heart. Each day you get a few pages to revise. Pages you find
        hard come back sooner, and pages you know well come back later.
      </p>

      <section className="card">
        <h2 className="small-heading">How much time do you have each day?</h2>
        <div className="minute-choices" role="radiogroup" aria-label="Daily revision time">
          {DAILY_MINUTES.map((m) => (
            <button key={m} type="button" role="radio" aria-checked={minutes === m}
              className={minutes === m ? "topic-chip topic-chip--active" : "topic-chip"} onClick={() => setMinutes(m)}>
              {m} min
            </button>
          ))}
        </div>
        <p className="muted small">{MINUTE_HINTS[minutes]} Busy days are fine: anything you miss simply waits for tomorrow.</p>
      </section>

      <section className="card">
        <h2 className="small-heading">Juz you have memorised</h2>
        <div className="juz-picker">
          {Array.from({ length: 30 }, (_, i) => i + 1).map((n) => (
            <button key={n} type="button" aria-pressed={juz.has(n)} className={juz.has(n) ? "juz-pick juz-pick--on" : "juz-pick"}
              onClick={() => toggleJuz(n)}>
              {n}
            </button>
          ))}
        </div>
        <p className="small">
          <button type="button" className="link-btn" onClick={() => setJuz(new Set(Array.from({ length: 30 }, (_, i) => i + 1)))}>
            I'm a hafiz/hafizah (all 30)
          </button>
          {" · "}
          <button type="button" className="link-btn" onClick={() => setJuz(new Set())}>Clear</button>
        </p>
      </section>

      <section className="card">
        <h2 className="small-heading">Single surahs</h2>
        <p className="muted small">Memorised a surah but not its whole juz? Add it here.</p>
        <div className="surah-add">
          <label htmlFor="surah-add" className="sr-only">Surah</label>
          <select id="surah-add" value={surahToAdd} onChange={(e) => setSurahToAdd(Number(e.target.value))}>
            {surahs.status === "ready"
              ? surahs.data.map((s) => <option key={s.number} value={s.number}>{s.number}. {s.name}</option>)
              : <option value={surahToAdd}>Surah {surahToAdd}</option>}
          </select>
          <button type="button" className="btn btn--secondary" onClick={addSurah}>Add</button>
        </div>
        {surahList.length > 0 && (
          <div className="topic-chips">
            {surahList.map((n) => (
              <button key={n} type="button" className="topic-chip topic-chip--active" aria-label={`Remove surah ${n}`}
                onClick={() => setSurahList((prev) => prev.filter((x) => x !== n))}>
                {surahs.status === "ready" ? surahs.data[n - 1].name : `Surah ${n}`} ✕
              </button>
            ))}
          </div>
        )}
        {otherPages.length > 0 && (
          <p className="small">
            Also keeping {otherPages.length} {otherPages.length === 1 ? "page" : "pages"} you added before.{" "}
            <button type="button" className="link-btn" onClick={() => setOtherPages([])}>Remove them</button>
          </p>
        )}
      </section>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="hifz-setup__actions">
        <button type="button" className="btn" disabled={saving || nothingChosen} onClick={save}>
          {saving ? "Saving…" : "Save and see today's revision"}
        </button>
        {surahList.length === 0 && (
          <span className="muted small">{estimatedPages} {estimatedPages === 1 ? "page" : "pages"} selected</span>
        )}
        {overview.hasProfile && <Link to="/app/revise" className="small">Cancel</Link>}
      </div>
      <p className="muted small">
        Still memorising? Pick what you know so far. Verses you mark as memorised on the Memorise page are added to
        your revision automatically.
      </p>
    </div>
  );
}
