import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { revisionApi } from "../api/revision";
import { BookmarkButton } from "../components/BookmarkButton";
import { FlashMessage } from "../components/FlashMessage";
import { useBookmarks } from "../hooks/useBookmarks";
import { useLoad } from "../hooks/useLoad";
import type { RevisionPageData, RevisionRating, RevisionVerse } from "../types/revision";

type Mode = "test" | "read";

const RATINGS: { rating: RevisionRating; label: string; hint: string }[] = [
  { rating: "Weak", label: "Weak", hint: "Many mistakes or I had to look" },
  { rating: "Okay", label: "Okay", hint: "A few hesitations" },
  { rating: "Strong", label: "Strong", hint: "Smooth, no mistakes" },
];

/** Revise one mushaf page: recite from the first words, reveal to check, then rate it. */
export function RevisePageSession() {
  const params = useParams();
  // A fresh component per page, so moving to the next page starts hidden with audio stopped.
  return <PageSession key={params.page} page={Number(params.page)} />;
}

function PageSession({ page }: { page: number }) {
  const valid = Number.isInteger(page) && page >= 1 && page <= 604;
  const navigate = useNavigate();

  const { state } = useLoad((signal) => (valid ? revisionApi.page(page, signal) : Promise.reject(new Error("That page doesn't exist. Pages go from 1 to 604."))), [page]);
  const bookmarks = useBookmarks();

  const [mode, setMode] = useState<Mode>("test");
  const [showTranslation, setShowTranslation] = useState(false);
  const [revealed, setRevealed] = useState(0); // verses revealed, in order
  const [playing, setPlaying] = useState<number | null>(null); // index of the verse playing
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const audio = useRef<HTMLAudioElement | null>(null);
  const playAll = useRef(false);

  // Stop audio when leaving the page.
  useEffect(() => () => {
    playAll.current = false;
    audio.current?.pause();
  }, []);

  function playVerse(data: RevisionPageData, index: number, continueAfter: boolean) {
    const v = data.verses[index];
    if (!v?.audioUrl) { setPlaying(null); return; }
    if (!audio.current) audio.current = new Audio();
    const a = audio.current;
    playAll.current = continueAfter;
    a.src = v.audioUrl;
    a.onended = () => {
      if (playAll.current && index + 1 < data.verses.length) playVerse(data, index + 1, true);
      else setPlaying(null);
    };
    a.onerror = () => {
      setPlaying(null);
      setError("Couldn't play the recitation. Check your internet connection.");
    };
    setError(null);
    setPlaying(index);
    void a.play().catch(() => setPlaying(null));
  }

  function stop() {
    playAll.current = false;
    audio.current?.pause();
    setPlaying(null);
  }

  async function rate(rating: RevisionRating) {
    setSaving(true);
    setError(null);
    stop();
    try {
      const result = await revisionApi.rate(page, rating);
      const overview = await revisionApi.overview();
      const next = overview.today.find((p) => p.page !== page);
      const message = `Page ${page} rated ${rating}. It comes back in ${result.intervalDays} ${result.intervalDays === 1 ? "day" : "days"}.`;
      navigate(next ? `/app/revise/${next.page}` : "/app/revise", { state: { message } });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not save your rating. Please try again.");
    } finally {
      setSaving(false);
    }
  }

  if (state.status === "loading") return <p className="muted">Loading page {valid ? page : ""}…</p>;
  if (state.status === "error") {
    return (
      <div className="card">
        <p className="error">{state.message}</p>
        <Link to="/app/revise" className="btn btn--secondary">Back to today's revision</Link>
      </div>
    );
  }

  const data = state.data;
  const count = data.verses.length;
  const allShown = mode === "read" || revealed >= count;

  return (
    <>
      <FlashMessage />
      <p className="eyebrow"><Link to="/app/revise">Today's revision</Link> › Page {data.page}</p>
      <h1>Page {data.page}</h1>
      <p className="muted">
        {data.surahs} · Juz {data.juz} · {count} verses
        {data.reciterName && <> · Recitation: {data.reciterName}</>}
      </p>

      <section className="card revise-toolbar">
        <div className="segmented" role="group" aria-label="Mode">
          <button type="button" aria-pressed={mode === "test"} onClick={() => { setMode("test"); setRevealed(0); }}>Test yourself</button>
          <button type="button" aria-pressed={mode === "read"} onClick={() => setMode("read")}>Read the page</button>
        </div>
        <label className="checkbox small"><input type="checkbox" checked={showTranslation} onChange={(e) => setShowTranslation(e.target.checked)} /> Translation</label>
        <div className="revise-toolbar__audio">
          {playing === null ? (
            <button type="button" className="btn btn--small btn--secondary" onClick={() => playVerse(data, 0, true)}>▶ Play page</button>
          ) : (
            <button type="button" className="btn btn--small btn--secondary" onClick={stop}>■ Stop</button>
          )}
        </div>
      </section>

      {mode === "test" && (
        <p className="notice">
          Recite each verse from memory, starting from its first words. Tap <strong>Reveal</strong> to check yourself.
        </p>
      )}

      <section className="card page-verses">
        {data.verses.map((v, i) => (
          <VerseBlock
            key={v.verseKey}
            verse={v}
            hidden={mode === "test" && i >= revealed}
            isNextToReveal={mode === "test" && i === revealed}
            playing={playing === i}
            showTranslation={showTranslation}
            bookmarked={bookmarks.keys.has(v.verseKey)}
            onBookmark={bookmarks.toggle}
            onReveal={() => setRevealed(i + 1)}
            onPlay={() => (playing === i ? stop() : playVerse(data, i, false))}
          />
        ))}
      </section>
      {bookmarks.error && <p className="error small">{bookmarks.error}</p>}

      {mode === "test" && !allShown && (
        <p className="center"><button type="button" className="btn btn--ghost" onClick={() => setRevealed(count)}>Reveal the whole page</button></p>
      )}

      <section className="card rate-card" aria-labelledby="rate-heading">
        <h2 id="rate-heading" className="small-heading">How did you recite this page?</h2>
        <div className="rate-buttons">
          {RATINGS.map((r) => (
            <button key={r.rating} type="button" className={`rate-btn rate-btn--${r.rating.toLowerCase()}`} disabled={saving} onClick={() => rate(r.rating)}>
              <strong>{r.label}</strong>
              <span>{r.hint}</span>
            </button>
          ))}
        </div>
        {error && <p className="error" role="alert">{error}</p>}
        <p className="muted small">Weak pages come back tomorrow. The stronger a page, the longer until you see it again.</p>
      </section>

      <nav className="memorise-pager">
        {data.page > 1 ? <Link className="btn btn--secondary" to={`/app/revise/${data.page - 1}`}>← Page {data.page - 1}</Link> : <span />}
        {data.page < 604 ? <Link className="btn btn--secondary" to={`/app/revise/${data.page + 1}`}>Page {data.page + 1} →</Link> : <span />}
      </nav>
    </>
  );
}

interface VerseBlockProps {
  verse: RevisionVerse;
  hidden: boolean;
  isNextToReveal: boolean;
  playing: boolean;
  showTranslation: boolean;
  bookmarked: boolean;
  onBookmark: (key: string) => void;
  onReveal: () => void;
  onPlay: () => void;
}

function VerseBlock({ verse: v, hidden, isNextToReveal, playing, showTranslation, bookmarked, onBookmark, onReveal, onPlay }: VerseBlockProps) {
  return (
    <article className={playing ? "page-verse page-verse--playing" : "page-verse"}>
      {v.verse === 1 && <p className="surah-start small">Start of a new surah</p>}
      <header className="page-verse__header">
        <span className="verse-card__key">{v.verseKey}</span>
        <span className="spacer" />
        {v.audioUrl && (
          <button type="button" className="bookmark-btn" onClick={onPlay} aria-label={playing ? `Stop ${v.verseKey}` : `Listen to ${v.verseKey}`}>
            {playing ? "■ Stop" : "▶ Listen"}
          </button>
        )}
        <BookmarkButton verseKey={v.verseKey} bookmarked={bookmarked} onToggle={onBookmark} />
      </header>
      {hidden ? (
        <div className="hint">
          <p className="hint__words" dir="rtl" lang="ar">{v.firstWords} …</p>
          {isNextToReveal && <button type="button" className="btn btn--small" onClick={onReveal}>Reveal verse {v.verse}</button>}
        </div>
      ) : (
        <>
          <p className="page-verse__arabic" dir="rtl" lang="ar">{v.arabicText}</p>
          {showTranslation && v.translation && <p className="muted small">{v.translation}</p>}
        </>
      )}
    </article>
  );
}
