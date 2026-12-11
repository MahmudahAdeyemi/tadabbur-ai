import { useState, type FormEvent } from "react";
import { studyApi } from "../api/study";
import { useLoad } from "../hooks/useLoad";
import type { TopicStudy } from "../types/study";

const MAX_TOPIC = 80;

/** Topic Study / Khutbah Prep: verses on a topic + study notes grounded in their tafsir. */
export function TopicStudyPage() {
  const { state: suggestions } = useLoad((signal) => studyApi.topicSuggestions(signal));
  const [topic, setTopic] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<TopicStudy | null>(null);

  async function study(t: string) {
    const value = t.trim();
    if (!value) return;
    setTopic(value);
    setBusy(true);
    setError(null);
    setResult(null);
    try {
      setResult(await studyApi.topic(value));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not prepare notes for this topic.");
    } finally {
      setBusy(false);
    }
  }

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    void study(topic);
  }

  return (
    <>
      <p className="eyebrow">Topic Study · Khutbah Prep</p>
      <h1>Study a topic</h1>
      <p className="muted">
        Get the verses on a topic with their tafsir, and an outline to help you prepare a talk or study circle.
      </p>

      <form className="verse-search" onSubmit={handleSubmit}>
        <label htmlFor="topic" className="sr-only">Topic</label>
        <input
          id="topic"
          value={topic}
          maxLength={MAX_TOPIC}
          placeholder="e.g. patience, honesty, gratitude"
          onChange={(e) => setTopic(e.target.value)}
        />
        <button type="submit" className="btn" disabled={busy || topic.trim().length < 3}>Prepare notes</button>
      </form>

      {suggestions.status === "ready" && (
        <section className="topic-suggestions">
          <h2 className="small-heading">Suggested topics for this Friday</h2>
          <div className="topic-chips">
            {suggestions.data.map((s) => (
              <button key={s.slug} type="button" className="topic-chip" disabled={busy} onClick={() => study(s.title)} title={s.description}>
                {s.title}
              </button>
            ))}
          </div>
        </section>
      )}

      {busy && <p className="muted">Finding the verses and reading their tafsir… this can take a few seconds.</p>}
      {error && <p className="error" role="alert">{error}</p>}
      {result && <TopicNotes study={result} />}
    </>
  );
}

function TopicNotes({ study }: { study: TopicStudy }) {
  const [copied, setCopied] = useState(false);
  const verseByKey = new Map(study.verses.map((v) => [v.verseKey, v]));

  async function copy() {
    try {
      await navigator.clipboard.writeText(toPlainText(study));
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      window.alert("Copying isn't available here. Please select the text and copy it instead.");
    }
  }

  return (
    <article className="topic-notes">
      <p className="notice notice--warning">{study.disclaimer}</p>

      <header className="topic-notes__header">
        <h2>{study.topic}</h2>
        <div className="topic-notes__actions">
          <button type="button" className="btn btn--small btn--secondary" onClick={copy}>
            {copied ? "Copied ✓" : "Copy notes"}
          </button>
          <button type="button" className="btn btn--small btn--ghost" onClick={() => window.print()}>Print</button>
        </div>
      </header>

      <section className="card">
        <h3>Introduction</h3>
        <p>{study.outline.introduction}</p>
      </section>

      {study.outline.points.map((point, i) => (
        <section key={point.title} className="card outline-point">
          <h3>{i + 1}. {point.title}</h3>
          <p>{point.explanation}</p>
          {point.verseKeys.map((key) => {
            const v = verseByKey.get(key);
            return v ? (
              <blockquote key={key} className="outline-point__verse">
                <span className="verse-card__key">{v.surahName} {v.verseKey}</span>
                <p dir="rtl" lang="ar" className="outline-point__arabic">{v.arabicText}</p>
                {v.translation && <p>{v.translation}</p>}
              </blockquote>
            ) : null;
          })}
        </section>
      ))}

      {study.outline.reflectionQuestions.length > 0 && (
        <section className="card">
          <h3>Questions for listeners</h3>
          <ul>{study.outline.reflectionQuestions.map((q) => <li key={q}>{q}</li>)}</ul>
        </section>
      )}

      <section className="card">
        <h3>Closing reminder</h3>
        <p>{study.outline.closingReminder}</p>
      </section>

      <details className="card topic-sources">
        <summary>All verses and tafsir used ({study.verses.length})</summary>
        {study.verses.map((v) => (
          <div key={v.verseKey} className="topic-source">
            <span className="verse-card__key">{v.surahName} {v.verseKey}</span>
            {v.translation && <p>{v.translation} <span className="source">({v.translationSource})</span></p>}
            {v.tafsirExcerpt && <p className="muted small">{v.tafsirExcerpt} <span className="source">({v.tafsirSource})</span></p>}
          </div>
        ))}
      </details>
    </article>
  );
}

/** Plain-text version for "Copy notes". Arabic is left out so the notes paste cleanly anywhere. */
function toPlainText(study: TopicStudy): string {
  const verse = new Map(study.verses.map((v) => [v.verseKey, v]));
  const lines: string[] = [
    `Study notes: ${study.topic}`,
    "",
    study.outline.introduction,
    "",
  ];
  study.outline.points.forEach((p, i) => {
    lines.push(`${i + 1}. ${p.title}`, p.explanation);
    p.verseKeys.forEach((k) => {
      const v = verse.get(k);
      if (v?.translation) lines.push(`   • ${v.surahName} ${k}: "${v.translation}"`);
    });
    lines.push("");
  });
  if (study.outline.reflectionQuestions.length) {
    lines.push("Questions for listeners:", ...study.outline.reflectionQuestions.map((q) => `- ${q}`), "");
  }
  lines.push(`Closing reminder: ${study.outline.closingReminder}`, "");
  const sources = [...new Set(study.verses.flatMap((v) => [v.translationSource, v.tafsirSource]).filter(Boolean))];
  lines.push(`Sources: ${sources.join(", ")}. Prepared with Tadabbur AI.`, study.disclaimer);
  return lines.join("\n");
}
