import { NavLink, Outlet, useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext";

/** The frame around every signed-in page: top bar with navigation. */
export function AppLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  function handleLogout() {
    // Leave the signed-in area first, then clear the session,
    // so the "please log in" redirect doesn't kick in.
    navigate("/", { replace: true, flushSync: true });
    logout();
  }

  return (
    <div className="app-shell">
      <header className="topbar">
        <NavLink to="/app" className="brand">Tadabbur AI</NavLink>
        <nav className="topbar__nav">
          <NavLink to="/app" end>Home</NavLink>
          <NavLink to="/app/revise">Revise</NavLink>
          <NavLink to="/app/memorise">Memorise</NavLink>
          <NavLink to="/app/listen">Listen</NavLink>
          <NavLink to="/app/read">Read</NavLink>
          <NavLink to="/app/topics">Topic Study</NavLink>
          <NavLink to="/app/bookmarks">Bookmarks</NavLink>
          <NavLink to="/app/reflections">Reflections</NavLink>
        </nav>
        <div className="topbar__user">
          {user?.isDemo ? <span className="badge">Demo</span> : <span className="muted small">{user?.email}</span>}
          <button className="btn btn--ghost" onClick={handleLogout}>Log out</button>
        </div>
      </header>
      <main className="page">
        <Outlet />
      </main>
    </div>
  );
}
