import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router";
import { planApi } from "../api/plan";
import { goalLabels, timeLabels } from "../lib/format";
import type { DailyTime, ReadingGoal } from "../types/plan";

const goals = Object.keys(goalLabels) as ReadingGoal[];
const times = Object.keys(timeLabels) as DailyTime[];

export function OnboardingPage() {
  const navigate = useNavigate();
  const [goal, setGoal] = useState<ReadingGoal | null>(null);
  const [time, setTime] = useState<DailyTime | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!goal || !time) return;
    setBusy(true);
    setError(null);
    try {
      await planApi.create(goal, time);
      navigate("/app", { replace: true });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not create your plan.");
      setBusy(false);
    }
  }

  return (
    <form className="onboarding" onSubmit={handleSubmit}>
      <h1>Let's set up your daily plan</h1>
      <p className="muted">Three quick questions. You can change this later.</p>

      <fieldset className="choice-group">
        <legend>1. What's your goal?</legend>
        {goals.map((g) => (
          <label key={g} className={goal === g ? "choice choice--selected" : "choice"}>
            <input type="radio" name="goal" value={g} checked={goal === g} onChange={() => setGoal(g)} />
            <span className="choice__title">{goalLabels[g].title}</span>
            <span className="choice__description">{goalLabels[g].description}</span>
          </label>
        ))}
      </fieldset>

      <fieldset className="choice-group">
        <legend>2. How much time do you have each day?</legend>
        <div className="choice-row">
          {times.map((t) => (
            <label key={t} className={time === t ? "choice choice--selected" : "choice"}>
              <input type="radio" name="time" value={t} checked={time === t} onChange={() => setTime(t)} />
              <span className="choice__title">{timeLabels[t]}</span>
            </label>
          ))}
        </div>
      </fieldset>

      <fieldset className="choice-group">
        <legend>3. Explanation language</legend>
        <label className="choice choice--selected choice--fixed">
          <input type="radio" name="language" checked readOnly />
          <span className="choice__title">English</span>
          <span className="choice__description">More languages are coming.</span>
        </label>
      </fieldset>

      {error && <p className="error" role="alert">{error}</p>}

      <button type="submit" className="btn" disabled={!goal || !time || busy}>
        {busy ? "Creating your plan…" : "Create my plan"}
      </button>
    </form>
  );
}
