import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext";

/** One click into the shared demo account, so judges never need to sign up. */
export function DemoButton({ className = "btn btn--secondary" }: { className?: string }) {
  const { loginAsDemo } = useAuth();
  const navigate = useNavigate();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [slow, setSlow] = useState(false);

  // The free server sleeps when unused; the first visit can take up to a minute.
  useEffect(() => {
    if (!busy) return;
    const timer = setTimeout(() => setSlow(true), 4000);
    return () => clearTimeout(timer);
  }, [busy]);

  async function handleClick() {
    setBusy(true);
    setSlow(false);
    setError(null);
    try {
      await loginAsDemo();
      navigate("/app", { replace: true });
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not open the demo.");
      setBusy(false);
    }
  }

  return (
    <>
      <button type="button" className={className} onClick={handleClick} disabled={busy}>
        {busy ? "Opening demo…" : "Try the demo"}
      </button>
      {busy && slow && <p className="muted small">Waking up the server. The first visit can take up to a minute…</p>}
      {error && <p className="error small">{error}</p>}
    </>
  );
}
