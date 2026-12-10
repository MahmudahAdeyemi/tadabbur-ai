import { Link } from "react-router";
import { useAuth } from "../auth/AuthContext";

export function DashboardPage() {
  const { user } = useAuth();

  return (
    <>
      <h1>Assalamu alaikum</h1>
      <p className="muted">{user?.isDemo ? "You're exploring the demo account." : user?.email}</p>

      <section className="card-grid">
        <article className="card card--primary">
          <h2>Today's session</h2>
          <p>Your personal reading plan will appear here after onboarding.</p>
          <Link to="/app/read" className="btn">Open the reader</Link>
        </article>
      </section>
    </>
  );
}
