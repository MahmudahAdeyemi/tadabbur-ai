import type { JuzStrength } from "../types/revision";

type Level = "none" | "weak" | "okay" | "strong" | "new";

/** How a juz is doing overall, from its pages' last ratings. */
function juzLevel(j: JuzStrength): Level {
  if (j.memorisedPages === 0) return "none";
  const rated = j.strong + j.okay + j.weak;
  if (rated === 0) return "new";
  if (j.weak / rated >= 0.25) return "weak";
  if (j.strong / rated >= 0.6) return "strong";
  return "okay";
}

const LEVEL_LABEL: Record<Level, string> = {
  none: "Not in your hifz",
  new: "Not revised yet",
  weak: "Needs work",
  okay: "Okay",
  strong: "Strong",
};

/** 30 tiles, one per juz, coloured by how strong the user's revision is. */
export function JuzMap({ juz }: { juz: JuzStrength[] }) {
  return (
    <div>
      <ol className="juz-map" aria-label="Strength of each juz">
        {juz.map((j) => {
          const level = juzLevel(j);
          const detail = j.memorisedPages === 0
            ? LEVEL_LABEL.none
            : `${LEVEL_LABEL[level]} · ${j.memorisedPages}/${j.totalPages} pages · ${j.strong} strong, ${j.okay} okay, ${j.weak} weak${j.due ? ` · ${j.due} due` : ""}`;
          return (
            <li key={j.juz} className={`juz-tile juz-tile--${level}`} title={`Juz ${j.juz}: ${detail}`}>
              <span className="juz-tile__num">{j.juz}</span>
              <span className="sr-only">Juz {j.juz}: {detail}</span>
              {j.due > 0 && <span className="juz-tile__due" aria-hidden="true">{j.due}</span>}
            </li>
          );
        })}
      </ol>
      <ul className="juz-legend small muted">
        {(["strong", "okay", "weak", "new", "none"] as Level[]).map((l) => (
          <li key={l}><span className={`juz-swatch juz-tile--${l}`} aria-hidden="true" /> {LEVEL_LABEL[l]}</li>
        ))}
        <li><span className="juz-legend__due" aria-hidden="true">3</span> pages due</li>
      </ul>
    </div>
  );
}
