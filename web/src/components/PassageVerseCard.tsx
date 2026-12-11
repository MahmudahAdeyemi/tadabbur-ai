import type { PassageVerse } from "../types/plan";
import { ExplainPanel } from "./ExplainPanel";

/** One verse in a session: Arabic, translation and the Explain button. */
export function PassageVerseCard({ verse }: { verse: PassageVerse }) {
  return (
    <article className="passage-verse">
      <span className="verse-card__key">{verse.verseKey}</span>

      {/* Arabic text is shown exactly as received from the Quran Foundation. */}
      <p className="verse-card__arabic" dir="rtl" lang="ar">{verse.arabicText}</p>

      {verse.translation ? (
        <p className="passage-verse__translation">{verse.translation.text}</p>
      ) : (
        <p className="muted small">No translation available for this verse.</p>
      )}

      <ExplainPanel verseKey={verse.verseKey} />
    </article>
  );
}
