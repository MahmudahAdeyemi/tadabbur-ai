import { Link } from "react-router";
import { useAuth } from "../auth/AuthContext";
import { DemoButton } from "../components/DemoButton";

export function LandingPage() {
  const { user } = useAuth();

  return (
    <main className="landing">
      <section className="landing__hero">
        <p className="eyebrow">Your daily Quran companion</p>
        <h1>Read. Understand. Reflect.</h1>
        <p className="lead">
          Tadabbur AI gives you a short daily reading, explains each verse from trusted tafsir with its
          sources shown, and helps you reflect on what it means for your life.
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
          <h3>A daily session</h3>
          <p>A small portion each day, sized to the time you have.</p>
        </div>
        <div className="feature">
          <h3>Grounded explanations</h3>
          <p>Every explanation is based on real tafsir and shows where it came from.</p>
        </div>
        <div className="feature">
          <h3>Private reflections</h3>
          <p>Write what a passage means to you. Only you can see it.</p>
        </div>
      </section>
    </main>
  );
}
