import { Link } from "react-router";
import { useAuth } from "../auth/AuthContext";
import { DemoButton } from "../components/DemoButton";

export function LandingPage() {
  const { user } = useAuth();

  return (
    <main className="landing">
      <section className="landing__hero">
        <p className="eyebrow">For huffaz and busy memorisers</p>
        <h1>Keep the Quran you've memorised.</h1>
        <p className="lead">
          Tell Tadabbur AI what you know by heart and how many minutes you have. Each day it gives you the right
          pages to revise. Weak pages come back sooner and strong ones later, so nothing slips away. When you
          want to understand what you recite, it explains each verse from trusted tafsir.
        </p>
        {user ? (
          <div className="landing__actions">
            <Link to="/app" className="btn">Open the app</Link>
          </div>
        ) : (
          <>
            <div className="landing__actions">
              <Link to="/register" className="btn">Get started</Link>
              <DemoButton />
            </div>
            <p className="muted small">
              Already have an account? <Link to="/login">Log in</Link>
            </p>
          </>
        )}
      </section>

      <section className="features">
        <div className="feature">
          <h3>Daily muraja'ah</h3>
          <p>Page-by-page revision from the Madani mushaf, sized to 5, 10 or 30 minutes. Rate each page and the schedule adapts.</p>
        </div>
        <div className="feature">
          <h3>Test yourself</h3>
          <p>See only the first words of each verse, recite, then reveal to check. A 30-juz map shows where you're strong.</p>
        </div>
        <div className="feature">
          <h3>Listen on the go</h3>
          <p>Too busy to sit down? Play today's pages back to back, with repeats for memorising new verses.</p>
        </div>
        <div className="feature">
          <h3>Understand what you recite</h3>
          <p>Explanations grounded in real tafsir with sources shown, topic study for talks, and a private journal.</p>
        </div>
      </section>
    </main>
  );
}
