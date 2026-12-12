import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { memoriseApi } from "../api/memorise";
import { revisionApi } from "../api/revision";
import { ProgressBar } from "../components/ProgressBar";
import { useLoad } from "../hooks/useLoad";
import type { MemorisationStatus, MemoriseSection, MemoriseVerse } from "../types/memorise";

const SECTION_SIZE = 20;
// Short surahs people often start with.
const QUICK_PICKS = [1, 112, 113, 114, 103, 108, 67];

type Mode = "listen" | "practise";

/** Memorise (lite): listen with repeat, hide-and-reveal practice, and mark each verse. */
export function MemorisePage() {
  const [params, setParams] = useSearchParams();
  const surah = Number(params.get("surah") ?? 67) || 67;
  const from = Number(params.get("from") ?? 1) || 1;

  const { state: surahs } = useLoad((signal) => memoriseApi.surahs(signal));
  const { state: hifz } = useLoad((signal) => revisionApi.overview(signal));
  const { state, setState } = useLoad((signal) => memoriseApi.section(surah, from, signal), [surah, from]);

  const [mode, setMode] = useState<Mode>("listen");
  const [repeat, setRepeat] = useState(false);
  const [playing, setPlaying] = useState<string | null>(null);
  const [revealed, setRevealed] = useState<Set<string>>(new Set());
  const [error, setError] = useState<string | null>(null);
  const audio = useRef<HTMLAudioElement | null>(null);

  // Stop audio when leaving the page or changing section.
  useEffect(() => () => audio.current?.pause(), [surah, from]);

  function go(nextSurah: number, nextFrom = 1) {
    audio.current?.pause();
    setPlaying(null);
    setRevealed(new Set());
    setParams({ surah: String(nextSurah), from: String(nextFrom) });
  }

  function play(v: MemoriseVerse) {
    if (!v.audioUrl) return;
    if (!audio.current) audio.current = new Audio();
    const a = audio.current;
    if (playing === v.verseKey && !a.paused) {
      a.pause();
      setPlaying(null);
      return;
    }
    a.src = v.audioUrl;
    a.loop = repeat;
    a.onended = () => setPlaying(null);
    a.onerror = () => {
      setPlaying(null);
      setError("Couldn't play the recitation. Check your internet connection.");
    };
    setError(null);
    void a.play().then(() => setPlaying(v.verseKey)).catch(() => setPlaying(null));
  }

  function toggleRepeat() {
    setRepeat((r) => {
      if (audio.current) audio.current.loop = !r;
      return !r;
    });
  }

  function reveal(key: string) {
    setRevealed((prev) => new Set(prev).add(key));
  }

  async function mark(v: MemoriseVerse, status: MemorisationStatus) {
    if (state.status !== "ready") return;
    const before = state.data;
    // Update the screen straight away; undo if saving fails.
    setState({ status: "ready", data: withStatus(before, v.verseKey, status) });
    setError(null);
    try {
      await memoriseApi.setStatus(v.verseKey, status);
    } catch (err) {
      setState({ status: "ready", data: before });
      setError(err instanceof Error ? err.message : "Could not save. Please try again.");
    }
  }

  return (
    <>
      <p className="eyebrow">Memorise</p>
      <h1>Memorise the Quran</h1>
      <p className="muted">Listen, practise from memory, then mark each verse. Memorised verses join your revision the next day.</p>
      {hifz.status === "ready" && hifz.data.hasProfile && (
        <p className="notice small">
          With {hifz.data.dailyMinutes} minutes a day, aim for about <strong>{hifz.data.newVersesPerDay} new verses</strong> today,
          after your <Link to="/app/revise">revision</Link>. Little and steady beats a lot at once.
        </p>
      )}

      <section className="memorise-picker">
        <label htmlFor="surah">Surah</label>
        <select id="surah" value={surah} onChange={(e) => go(Number(e.target.value))}>
          {surahs.status === "ready"
            ? surahs.data.map((s) => (
                <option key={s.number} value={s.number}>{s.number}. {s.name} ({s.verseCount} verses)</option>
              ))
            : <option value={surah}>Surah {surah}</option>}
        </select>
        <div className="topic-chips">
          {surahs.status === "ready" && QUICK_PICKS.map((n) => {
            const s = surahs.data[n - 1];
            return (
              <button key={n} type="button" className={n === surah ? "topic-chip topic-chip--active" : "topic-chip"} onClick={() => go(n)}>
                {s.name}
              </button>
            );
          })}
        </div>
      </section>

      {state.status === "loading" && <p className="muted">Loading verses…</p>}
      {state.status === "error" && <p className="error">{state.message}</p>}
      {error && <p className="error" role="alert">{error}</p>}

      {state.status === "ready" && (
        <SectionView
          section={state.data}
          mode={mode}
          repeat={repeat}
          playing={playing}
          revealed={revealed}
          onMode={(m) => { setMode(m); setRevealed(new Set()); }}
          onRepeat={toggleRepeat}
          onPlay={play}
          onReveal={reveal}
          onMark={mark}
          onPage={(f) => go(surah, f)}
        />
      )}
    </>
  );
}

interface SectionViewProps {
  section: MemoriseSection;
  mode: Mode;
  repeat: boolean;
  playing: string | null;
  revealed: Set<string>;
  onMode: (m: Mode) => void;
  onRepeat: () => void;
  onPlay: (v: MemoriseVerse) => void;
  onReveal: (key: string) => void;
  onMark: (v: MemoriseVerse, s: MemorisationStatus) => void;
  onPage: (from: number) => void;
}

function SectionView(p: SectionViewProps) {
  const { section } = p;
  const total = section.verses.length;
  const hasPrev = section.from > 1;
  const hasNext = section.to < section.surahVerseCount;

  return (
    <>
      <section className="card memorise-toolbar">
        <div>
          <h2>{section.surahName}</h2>
          <p className="muted small">
            Verses {section.from}–{section.to} of {section.surahVerseCount}
            {section.reciterName && <> · Recitation: {section.reciterName}</>}
          </p>
          <ProgressBar value={(section.memorisedInSection * 100) / Math.max(total, 1)} label="Verses memorised in this section" />
          <p className="small">{section.memorisedInSection} of {total} memorised</p>
        </div>
        <div className="memorise-controls">
          <div className="segmented" role="group" aria-label="Mode">
            <button type="button" aria-pressed={p.mode === "listen"} onClick={() => p.onMode("listen")}>Listen &amp; read</button>
            <button type="button" aria-pressed={p.mode === "practise"} onClick={() => p.onMode("practise")}>Practise</button>
          </div>
          <label className="checkbox">
            <input type="checkbox" checked={p.repeat} onChange={p.onRepeat} /> Repeat each verse
          </label>
        </div>
      </section>

      {p.mode === "practise" && (
        <p className="notice">Recite each verse from memory, then tap <strong>Reveal</strong> to check yourself.</p>
      )}

      <section className="passage">
        {section.verses.map((v) => {
          const hidden = p.mode === "practise" && !p.revealed.has(v.verseKey);
          return (
            <article key={v.verseKey} className={v.status === "Memorised" ? "memorise-verse memorise-verse--done" : "memorise-verse"}>
              <header className="memorise-verse__header">
                <span className="verse-card__key">{v.verseKey}</span>
                {v.status === "Memorised" && <span className="badge">Memorised ✓</span>}
                {v.status === "NeedsPractice" && <span className="badge badge--amber">Needs practice</span>}
              </header>

              {hidden ? (
                <button type="button" className="memorise-hidden" onClick={() => p.onReveal(v.verseKey)}>
                  Reveal verse {v.verse}
                </button>
              ) : (
                <>
                  <p className="verse-card__arabic" dir="rtl" lang="ar">{v.arabicText}</p>
                  {v.translation && <p className="muted small">{v.translation}</p>}
                </>
              )}

              <div className="memorise-verse__actions">
                {v.audioUrl && (
                  <button type="button" className="btn btn--small btn--secondary" onClick={() => p.onPlay(v)}>
                    {p.playing === v.verseKey ? "■ Stop" : "▶ Listen"}
                  </button>
                )}
                <button type="button" className="btn btn--small" disabled={v.status === "Memorised"} onClick={() => p.onMark(v, "Memorised")}>
                  Memorised
                </button>
                <button type="button" className="btn btn--small btn--ghost" disabled={v.status === "NeedsPractice"} onClick={() => p.onMark(v, "NeedsPractice")}>
                  Needs practice
                </button>
              </div>
            </article>
          );
        })}
      </section>

      <nav className="memorise-pager">
        <button type="button" className="btn btn--secondary" disabled={!hasPrev} onClick={() => p.onPage(Math.max(1, section.from - SECTION_SIZE))}>
          ← Previous verses
        </button>
        <button type="button" className="btn btn--secondary" disabled={!hasNext} onClick={() => p.onPage(section.to + 1)}>
          Next verses →
        </button>
      </nav>
    </>
  );
}

function withStatus(section: MemoriseSection, verseKey: string, status: MemorisationStatus): MemoriseSection {
  const verses = section.verses.map((v) => (v.verseKey === verseKey ? { ...v, status } : v));
  return { ...section, verses, memorisedInSection: verses.filter((v) => v.status === "Memorised").length };
}
