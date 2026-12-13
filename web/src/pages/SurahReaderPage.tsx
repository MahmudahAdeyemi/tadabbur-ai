import { useCallback, useEffect, useRef, useState } from "react";
import { Link, useParams, useSearchParams } from "react-router";
import { readerApi, saveLastRead } from "../api/reader";
import { BookmarkButton } from "../components/BookmarkButton";
import { ExplainPanel } from "../components/ExplainPanel";
import { useBookmarks } from "../hooks/useBookmarks";
import type { ReaderChunk, ReaderVerse, SurahListItem } from "../types/reader";

type Status = { kind: "loading" } | { kind: "error"; message: string } | { kind: "ready" };

/** Reads one surah top to bottom like a normal Quran app, loading more verses as you go. */
export function SurahReaderPage() {
  const { surah } = useParams();
  const [params] = useSearchParams();
  const n = Number(surah);
  if (!(Number.isInteger(n) && n >= 1 && n <= 114)) {
    return (
      <div className="card">
        <p className="error">That surah doesn't exist. Surahs go from 1 to 114.</p>
        <Link to="/app/read" className="btn btn--secondary">All surahs</Link>
      </div>
    );
  }
  // New surah or new target verse: start fresh.
  return <SurahReader key={`${surah}:${params.get("verse") ?? ""}`} surah={Number(surah)} startVerse={Number(params.get("verse")) || 1} />;
}

function SurahReader({ surah, startVerse }: { surah: number; startVerse: number }) {
  const [info, setInfo] = useState<SurahListItem | null>(null);
  const [verses, setVerses] = useState<ReaderVerse[]>([]);
  const [meta, setMeta] = useState<Pick<ReaderChunk, "showBismillah" | "translationName" | "reciterName" | "previousFrom" | "nextFrom"> | null>(null);
  const [status, setStatus] = useState<Status>({ kind: "loading" });
  const [loadingMore, setLoadingMore] = useState<"before" | "after" | null>(null);
  const [showTranslation, setShowTranslation] = useState(true);
  const [playing, setPlaying] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const bookmarks = useBookmarks();

  const audio = useRef<HTMLAudioElement | null>(null);
  const continuous = useRef(false);
  const versesRef = useRef<ReaderVerse[]>([]);
  const nextFromRef = useRef<number | null>(null);
  const sentinel = useRef<HTMLDivElement | null>(null);
  useEffect(() => { versesRef.current = verses; nextFromRef.current = meta?.nextFrom ?? null; }, [verses, meta]);
  // Playback moves on to the next verse by itself; this ref always holds the latest play function.
  const playRef = useRef<(verseKey: string, keepGoing: boolean) => Promise<void>>(async () => {});

  // First chunk, starting at the requested verse.
  useEffect(() => {
    const controller = new AbortController();
    readerApi.chunk(surah, startVerse, controller.signal)
      .then((chunk) => {
        setInfo(chunk.surah);
        setVerses(chunk.verses);
        setMeta(chunk);
        setStatus({ kind: "ready" });
        if (startVerse > 1) requestAnimationFrame(() => document.getElementById(`v-${surah}-${startVerse}`)?.scrollIntoView({ block: "start" }));
      })
      .catch((err: unknown) => {
        if (controller.signal.aborted) return;
        setStatus({ kind: "error", message: err instanceof Error ? err.message : "Could not load this surah." });
      });
    return () => controller.abort();
  }, [surah, startVerse]);

  // Stop audio when leaving.
  useEffect(() => () => { continuous.current = false; audio.current?.pause(); }, []);

  const loadAfter = useCallback(async () => {
    const from = nextFromRef.current;
    if (!from || loadingMore) return null;
    setLoadingMore("after");
    try {
      const chunk = await readerApi.chunk(surah, from);
      setVerses((prev) => [...prev, ...chunk.verses]);
      setMeta((prev) => (prev ? { ...prev, nextFrom: chunk.nextFrom } : prev));
      nextFromRef.current = chunk.nextFrom;
      versesRef.current = [...versesRef.current, ...chunk.verses];
      return chunk;
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not load more verses.");
      return null;
    } finally {
      setLoadingMore(null);
    }
  }, [surah, loadingMore]);

  async function loadBefore() {
    if (!meta?.previousFrom) return;
    setLoadingMore("before");
    try {
      const chunk = await readerApi.chunk(surah, meta.previousFrom);
      const firstLoaded = verses[0]?.verse ?? Infinity;
      setVerses((prev) => [...chunk.verses.filter((v) => v.verse < firstLoaded), ...prev]);
      setMeta((prev) => (prev ? { ...prev, previousFrom: chunk.previousFrom, showBismillah: chunk.showBismillah } : prev));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not load earlier verses.");
    } finally {
      setLoadingMore(null);
    }
  }

  // Load the next verses automatically when the bottom comes into view.
  useEffect(() => {
    const el = sentinel.current;
    if (!el || !meta?.nextFrom) return;
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((e) => e.isIntersecting)) void loadAfter();
    }, { rootMargin: "600px" });
    observer.observe(el);
    return () => observer.disconnect();
  }, [meta?.nextFrom, loadAfter]);

  // Remember the verse at the top of the screen for "Continue reading".
  useEffect(() => {
    if (!info || verses.length === 0) return;
    let timer: number | undefined;
    const observer = new IntersectionObserver((entries) => {
      const top = entries.filter((e) => e.isIntersecting).sort((a, b) => a.boundingClientRect.top - b.boundingClientRect.top)[0];
      if (!top) return;
      const verse = Number((top.target as HTMLElement).dataset.verse);
      window.clearTimeout(timer);
      timer = window.setTimeout(() => saveLastRead({ surah: info.number, verse, name: info.name, at: new Date().toISOString() }), 800);
    }, { rootMargin: "-80px 0px -60% 0px" });
    document.querySelectorAll<HTMLElement>(".reader-verse").forEach((el) => observer.observe(el));
    return () => { observer.disconnect(); window.clearTimeout(timer); };
  }, [info, verses]);

  const play = useCallback(async (verseKey: string, keepGoing: boolean) => {
    const list = versesRef.current;
    const index = list.findIndex((v) => v.verseKey === verseKey);
    const v = list[index];
    if (!v?.audioUrl) { setPlaying(null); return; }
    if (!audio.current) audio.current = new Audio();
    const a = audio.current;
    continuous.current = keepGoing;
    a.src = v.audioUrl;
    a.onended = async () => {
      if (!continuous.current) { setPlaying(null); return; }
      let next = versesRef.current[index + 1];
      if (!next && nextFromRef.current) next = (await loadAfter())?.verses[0] ?? versesRef.current[index + 1];
      if (next) void playRef.current(next.verseKey, true);
      else setPlaying(null);
    };
    a.onerror = () => { setPlaying(null); setError("Couldn't play the recitation. Check your internet connection."); };
    setError(null);
    setPlaying(verseKey);
    document.getElementById(`v-${v.verseKey.replace(":", "-")}`)?.scrollIntoView({ block: "nearest", behavior: "smooth" });
    try { await a.play(); } catch { setPlaying(null); }
  }, [loadAfter]);
  useEffect(() => { playRef.current = play; }, [play]);

  function stop() {
    continuous.current = false;
    audio.current?.pause();
    setPlaying(null);
  }

  if (status.kind === "loading") return <p className="muted">Loading…</p>;
  if (status.kind === "error" || !info || !meta) {
    return (
      <div className="card">
        <p className="error">{status.kind === "error" ? status.message : "Could not load this surah."}</p>
        <Link to="/app/read" className="btn btn--secondary">All surahs</Link>
      </div>
    );
  }

  return (
    <>
      <p className="eyebrow"><Link to="/app/read">All surahs</Link> › {info.name}</p>

      <header className="surah-header card">
        <p className="surah-header__arabic" dir="rtl" lang="ar">{info.arabicName}</p>
        <h1>{info.number}. {info.name}</h1>
        <p className="muted">{info.meaning} · {info.revelationPlace} · {info.verseCount} verses · starts on page {info.startPage}, juz {info.juz}</p>
      </header>

      <section className="card revise-toolbar reader-toolbar">
        <label className="checkbox small">
          <input type="checkbox" checked={showTranslation} onChange={(e) => setShowTranslation(e.target.checked)} /> Translation
        </label>
        {meta.reciterName && (playing ? (
          <button type="button" className="btn btn--small btn--secondary" onClick={stop}>■ Stop</button>
        ) : (
          <button type="button" className="btn btn--small btn--secondary" onClick={() => verses[0] && void play(verses[0].verseKey, true)}>
            ▶ Play {verses[0]?.verse === 1 ? "surah" : `from verse ${verses[0]?.verse}`}
          </button>
        ))}
      </section>
      {error && <p className="error" role="alert">{error}</p>}

      {meta.previousFrom && (
        <p className="center">
          <button type="button" className="btn btn--ghost" disabled={loadingMore !== null} onClick={() => void loadBefore()}>
            {loadingMore === "before" ? "Loading…" : "↑ Show earlier verses"}
          </button>
        </p>
      )}

      <section className="card reader-verses">
        {meta.showBismillah && <p className="bismillah" dir="rtl" lang="ar">بِسْمِ ٱللَّهِ ٱلرَّحْمَـٰنِ ٱلرَّحِيمِ</p>}
        {verses.map((v, i) => (
          <div key={v.verseKey}>
            {i > 0 && v.page !== verses[i - 1].page && <p className="page-marker"><span>Page {v.page}</span></p>}
            <article
              id={`v-${v.verseKey.replace(":", "-")}`}
              data-verse={v.verse}
              className={[
                "reader-verse",
                playing === v.verseKey && "reader-verse--playing",
                v.verse === startVerse && startVerse > 1 && "reader-verse--target",
              ].filter(Boolean).join(" ")}
            >
              <p className="reader-verse__arabic" dir="rtl" lang="ar">
                {v.arabicText} <span className="ayah-number" aria-label={`verse ${v.verse}`}>{toArabicDigits(v.verse)}</span>
              </p>
              {showTranslation && v.translation && <p className="reader-verse__translation"><strong>{v.verse}.</strong> {v.translation}</p>}
              <div className="reader-verse__actions">
                <span className="verse-card__key">{v.verseKey}</span>
                {v.audioUrl && (
                  <button type="button" className="bookmark-btn" onClick={() => (playing === v.verseKey ? stop() : void play(v.verseKey, true))}
                    aria-label={playing === v.verseKey ? `Stop ${v.verseKey}` : `Play from ${v.verseKey}`}>
                    {playing === v.verseKey ? "■ Stop" : "▶ Play"}
                  </button>
                )}
                <BookmarkButton verseKey={v.verseKey} bookmarked={bookmarks.keys.has(v.verseKey)} onToggle={bookmarks.toggle} />
                <ExplainPanel verseKey={v.verseKey} />
              </div>
            </article>
          </div>
        ))}
        <div ref={sentinel} />
        {meta.nextFrom && (
          <p className="center">
            <button type="button" className="btn btn--ghost" disabled={loadingMore !== null} onClick={() => void loadAfter()}>
              {loadingMore === "after" ? "Loading…" : "Load more verses"}
            </button>
          </p>
        )}
      </section>
      {bookmarks.error && <p className="error small">{bookmarks.error}</p>}
      {meta.translationName && showTranslation && <p className="muted small">Translation: {meta.translationName}</p>}

      <nav className="memorise-pager">
        {info.number > 1 ? <Link className="btn btn--secondary" to={`/app/read/${info.number - 1}`}>← Surah {info.number - 1}</Link> : <span />}
        {info.number < 114 ? <Link className="btn btn--secondary" to={`/app/read/${info.number + 1}`}>Surah {info.number + 1} →</Link> : <span />}
      </nav>
    </>
  );
}

function toArabicDigits(n: number) {
  return String(n).replace(/\d/g, (d) => "٠١٢٣٤٥٦٧٨٩"[Number(d)]);
}
