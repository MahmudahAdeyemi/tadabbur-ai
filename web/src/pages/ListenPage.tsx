import { useCallback, useEffect, useRef, useState } from "react";
import { Link } from "react-router";
import { revisionApi } from "../api/revision";
import { useLoad } from "../hooks/useLoad";
import type { RevisionPageData, RevisionQueueItem } from "../types/revision";

const REPEATS = [1, 3, 5] as const;

interface Position { pageIndex: number; verseIndex: number }

/**
 * Listen mode for busy days: plays today's revision pages verse by verse, one after another,
 * so you can revise on the bus or while cooking. Optional repeats help with memorising.
 */
export function ListenPage() {
  const { state } = useLoad((signal) => revisionApi.overview(signal));
  const pages: RevisionQueueItem[] = state.status === "ready" ? [...state.data.today, ...state.data.doneToday] : [];

  const [position, setPosition] = useState<Position>({ pageIndex: 0, verseIndex: 0 });
  const [current, setCurrent] = useState<RevisionPageData | null>(null);
  const [playing, setPlaying] = useState(false);
  const [finished, setFinished] = useState(false);
  const [repeats, setRepeats] = useState<number>(1);
  const [loopPage, setLoopPage] = useState(false);
  const [showText, setShowText] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const audio = useRef<HTMLAudioElement | null>(null);
  const cache = useRef(new Map<number, RevisionPageData>());
  const playCount = useRef(0);
  // Settings read inside audio callbacks, kept in refs so callbacks always see the latest values.
  const settings = useRef({ repeats, loopPage });
  useEffect(() => { settings.current = { repeats, loopPage }; }, [repeats, loopPage]);
  // The player calls itself when a verse ends; this ref always holds the latest version.
  const playAtRef = useRef<(pos: Position, fresh?: boolean) => Promise<void>>(async () => {});

  useEffect(() => () => audio.current?.pause(), []);

  const loadPage = useCallback(async (page: number) => {
    const cached = cache.current.get(page);
    if (cached) return cached;
    const data = await revisionApi.page(page);
    cache.current.set(page, data);
    return data;
  }, []);

  const playAt = useCallback(async (pos: Position, fresh = true) => {
    const item = pages[pos.pageIndex];
    if (!item) { setPlaying(false); setFinished(true); return; }
    setError(null);
    setFinished(false);
    try {
      const data = await loadPage(item.page);
      const verse = data.verses[pos.verseIndex];
      setCurrent(data);
      setPosition(pos);
      if (!verse?.audioUrl) throw new Error("No recitation audio for this verse.");
      if (fresh) playCount.current = 0;
      if (!audio.current) audio.current = new Audio();
      const a = audio.current;
      a.src = verse.audioUrl;
      a.onended = () => {
        playCount.current++;
        if (playCount.current < settings.current.repeats) { void playAtRef.current(pos, false); return; }
        const last = pos.verseIndex + 1 >= data.verses.length;
        if (!last) void playAtRef.current({ pageIndex: pos.pageIndex, verseIndex: pos.verseIndex + 1 });
        else if (settings.current.loopPage) void playAtRef.current({ pageIndex: pos.pageIndex, verseIndex: 0 });
        else void playAtRef.current({ pageIndex: pos.pageIndex + 1, verseIndex: 0 });
      };
      a.onerror = () => { setPlaying(false); setError("Couldn't play the recitation. Check your internet connection."); };
      if ("mediaSession" in navigator && typeof MediaMetadata !== "undefined") {
        navigator.mediaSession.metadata = new MediaMetadata({
          title: `${verse.verseKey} · Page ${data.page}`,
          artist: data.reciterName ?? "Recitation",
          album: "Tadabbur AI · Revision",
        });
      }
      await a.play();
      setPlaying(true);
    } catch (err) {
      setPlaying(false);
      setError(err instanceof Error ? err.message : "Couldn't play the recitation.");
    }
  // pages changes identity each render; its contents only change when the overview loads
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [loadPage, state.status]);
  useEffect(() => { playAtRef.current = playAt; }, [playAt]);

  function togglePlay() {
    const a = audio.current;
    if (playing && a) { a.pause(); setPlaying(false); return; }
    if (a && current && !finished && a.src) { void a.play().then(() => setPlaying(true)); return; }
    void playAt(finished ? { pageIndex: 0, verseIndex: 0 } : position);
  }

  function step(delta: number) {
    if (!current) return;
    let { pageIndex, verseIndex } = position;
    verseIndex += delta;
    if (verseIndex < 0) { pageIndex = Math.max(0, pageIndex - 1); verseIndex = 0; }
    else if (verseIndex >= current.verses.length) { pageIndex += 1; verseIndex = 0; }
    void playAt({ pageIndex, verseIndex });
  }

  if (state.status === "loading") return <p className="muted">Loading…</p>;
  if (state.status === "error") return <p className="error">{state.message}</p>;
  if (!state.data.hasProfile) {
    return (
      <div className="card">
        <h1>Listen mode</h1>
        <p className="muted">Set up your hifz first, and your daily revision pages will play here.</p>
        <Link to="/app/hifz/setup" className="btn">Set up hifz revision</Link>
      </div>
    );
  }
  if (pages.length === 0) {
    return (
      <div className="card">
        <h1>Listen mode</h1>
        <p className="muted">No pages are due today. Come back tomorrow, or practise new verses.</p>
        <Link to="/app/memorise" className="btn btn--secondary">Memorise</Link>
      </div>
    );
  }

  const verse = current?.verses[position.verseIndex];

  return (
    <>
      <p className="eyebrow"><Link to="/app/revise">Today's revision</Link> › Listen</p>
      <h1>Listen mode</h1>
      <p className="muted">
        Today's {pages.length} {pages.length === 1 ? "page plays" : "pages play"} one verse after another. Recite along,
        on the bus, while cooking, or before you sleep.
      </p>

      <section className="card listen-player">
        <p className="small muted">
          {current ? <>Page {current.page} · {current.surahs} · verse {position.verseIndex + 1} of {current.verses.length}</> : <>Page {pages[0].page} · {pages[0].surahs}</>}
        </p>
        {verse && showText ? (
          <>
            <p className="verse-card__arabic listen-player__arabic" dir="rtl" lang="ar">{verse.arabicText}</p>
            {verse.translation && <p className="muted small">{verse.verseKey} · {verse.translation}</p>}
          </>
        ) : verse ? (
          <p className="listen-player__hidden">{verse.verseKey}</p>
        ) : (
          <p className="listen-player__hidden">Press play to start</p>
        )}
        {finished && <p className="notice">That was all of today's pages. Alhamdulillah.</p>}

        <div className="listen-controls">
          <button type="button" className="btn btn--secondary" onClick={() => step(-1)} disabled={!current} aria-label="Previous verse">⏮</button>
          <button type="button" className="btn listen-controls__play" onClick={togglePlay}>{playing ? "❚❚ Pause" : "▶ Play"}</button>
          <button type="button" className="btn btn--secondary" onClick={() => step(1)} disabled={!current} aria-label="Next verse">⏭</button>
        </div>

        <div className="listen-options">
          <div className="segmented" role="group" aria-label="Times to play each verse">
            {REPEATS.map((r) => (
              <button key={r} type="button" aria-pressed={repeats === r} onClick={() => setRepeats(r)}>{r}×</button>
            ))}
          </div>
          <label className="checkbox"><input type="checkbox" checked={loopPage} onChange={(e) => setLoopPage(e.target.checked)} /> Repeat this page</label>
          <label className="checkbox"><input type="checkbox" checked={showText} onChange={(e) => setShowText(e.target.checked)} /> Show text</label>
        </div>
        <p className="muted small">Tip: play each verse 3× to help memorise, or hide the text and recite along.</p>
        {error && <p className="error" role="alert">{error}</p>}
      </section>

      <ol className="queue">
        {pages.map((p, i) => (
          <li key={p.page}>
            <button type="button" className={i === position.pageIndex && current ? "queue__item queue__item--current" : "queue__item"}
              onClick={() => void playAt({ pageIndex: i, verseIndex: 0 })}>
              <span className="queue__page">Page {p.page}</span>
              <span className="queue__detail">{p.surahs} · {p.firstVerseKey}–{p.lastVerseKey}</span>
            </button>
          </li>
        ))}
      </ol>
    </>
  );
}
