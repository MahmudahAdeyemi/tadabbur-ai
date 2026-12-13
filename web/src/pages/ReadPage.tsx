import { useMemo, useState, type FormEvent } from "react";
import { Link, Navigate, useNavigate, useSearchParams } from "react-router";
import { loadLastRead, readerApi } from "../api/reader";
import { useLoad } from "../hooks/useLoad";
import type { SurahListItem } from "../types/reader";

/** The Quran reader's home: continue where you stopped, jump to a verse, or pick a surah. */
export function ReadPage() {
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const { state } = useLoad((signal) => readerApi.surahs(signal));
  const [lastRead] = useState(loadLastRead);
  const [search, setSearch] = useState("");
  const [goTo, setGoTo] = useState("");
  const [goToError, setGoToError] = useState<string | null>(null);

  const filtered = useMemo(() => {
    if (state.status !== "ready") return [];
    return filterSurahs(state.data, search);
  }, [state, search]);

  // Old links like /app/read?verse=2:255 open the surah at that verse.
  const old = params.get("verse")?.match(/^(\d{1,3}):(\d{1,3})$/);
  if (old) return <Navigate to={`/app/read/${old[1]}?verse=${old[2]}`} replace />;

  function handleGoTo(e: FormEvent) {
    e.preventDefault();
    const m = goTo.trim().match(/^(\d{1,3})\s*[:.]\s*(\d{1,3})$/);
    const surahs = state.status === "ready" ? state.data : [];
    const surah = m ? surahs[Number(m[1]) - 1] : undefined;
    if (!m || !surah || Number(m[2]) < 1 || Number(m[2]) > surah.verseCount) {
      setGoToError(surah ? `${surah.name} has ${surah.verseCount} verses.` : "Type a verse like 2:255 (surah:verse).");
      return;
    }
    navigate(`/app/read/${m[1]}?verse=${m[2]}`);
  }

  return (
    <>
      <p className="eyebrow">Read</p>
      <h1>The Quran</h1>

      {lastRead && (
        <Link to={`/app/read/${lastRead.surah}?verse=${lastRead.verse}`} className="card card--link card--primary continue-card">
          <p className="eyebrow">Continue reading</p>
          <h3>{lastRead.name} · verse {lastRead.verse}</h3>
          <p className="muted small">Pick up where you stopped.</p>
        </Link>
      )}

      <div className="reader-tools">
        <label className="reader-search">
          <span className="sr-only">Search surahs</span>
          <input type="search" placeholder="Search by name, meaning or number…" value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <form className="reader-goto" onSubmit={handleGoTo}>
          <label htmlFor="goto" className="sr-only">Go to verse</label>
          <input id="goto" placeholder="Go to verse, e.g. 2:255" value={goTo} onChange={(e) => { setGoTo(e.target.value); setGoToError(null); }} />
          <button type="submit" className="btn btn--secondary">Go</button>
        </form>
      </div>
      {goToError && <p className="error small" role="alert">{goToError}</p>}

      {state.status === "loading" && <p className="muted">Loading surahs…</p>}
      {state.status === "error" && <p className="error">{state.message}</p>}
      {state.status === "ready" && filtered.length === 0 && <p className="muted">No surah matches “{search}”.</p>}

      <ol className="surah-list">
        {filtered.map((s) => (
          <li key={s.number}>
            <Link to={`/app/read/${s.number}`} className="surah-row">
              <span className="surah-row__num">{s.number}</span>
              <span className="surah-row__main">
                <span className="surah-row__name">{s.name}</span>
                <span className="surah-row__meta">{s.meaning} · {s.revelationPlace} · {s.verseCount} verses</span>
              </span>
              <span className="surah-row__arabic" dir="rtl" lang="ar">{s.arabicName}</span>
            </Link>
          </li>
        ))}
      </ol>
    </>
  );
}

/** Matches number, transliterated name (ignoring hyphens, apostrophes and "Al-") or English meaning. */
function filterSurahs(surahs: SurahListItem[], search: string): SurahListItem[] {
  const q = normalise(search);
  if (!q) return surahs;
  return surahs.filter((s) =>
    String(s.number) === q || normalise(s.name).includes(q) || normalise(s.meaning).includes(q) || s.arabicName.includes(search.trim()));
}

function normalise(text: string) {
  return text.toLowerCase().replace(/['’`\-\s]/g, "").replace(/^(al|an|ar|as|at|ad|adh|az|ash)(?=.)/, "");
}
