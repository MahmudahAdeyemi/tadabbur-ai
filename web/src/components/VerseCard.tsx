import DOMPurify from "dompurify";
import { useMemo, type ReactNode } from "react";
import type { VerseStudy } from "../types/quran";

interface VerseCardProps {
  verse: VerseStudy;
  /** Buttons shown in the card header, e.g. a bookmark button. */
  actions?: ReactNode;
}

export function VerseCard({ verse, actions }: VerseCardProps) {
  // Tafsir arrives as HTML from the source. Sanitise it so no scripts or unsafe markup can run.
  const safeTafsirHtml = useMemo(
    () => (verse.tafsir ? DOMPurify.sanitize(verse.tafsir.html) : ""),
    [verse.tafsir],
  );

  return (
    <article className="verse-card">
      <header className="verse-card__header">
        <span className="verse-card__key">{verse.verseKey}</span>
        {actions && <span className="verse-card__actions">{actions}</span>}
      </header>

      {/* Arabic text is shown exactly as received. */}
      <p className="verse-card__arabic" dir="rtl" lang="ar">
        {verse.arabicText}
      </p>

      {verse.translation ? (
        <section className="verse-card__translation">
          <p>{verse.translation.text}</p>
          <p className="source">Translation: {verse.translation.sourceName}</p>
        </section>
      ) : (
        <p className="muted">No translation available for this verse.</p>
      )}

      {verse.tafsir ? (
        <details className="verse-card__tafsir">
          <summary>Read the tafsir · {verse.tafsir.sourceName}</summary>
          <div className="tafsir-body" dangerouslySetInnerHTML={{ __html: safeTafsirHtml }} />
        </details>
      ) : (
        <p className="muted">No tafsir available for this verse.</p>
      )}
    </article>
  );
}
