import { useState } from "react";
import { useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext";

/** One click into the shared demo account, so judges never need to sign up. */
export function DemoButton({ className = "btn btn--secondary" }: { className?: string }) {
  const { loginAsDemo } = useAuth();
  const navigate = useNavigate();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleClick() {
    setBusy(true);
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
      {error && <p className="error small">{error}</p>}
    </>
  );
}
