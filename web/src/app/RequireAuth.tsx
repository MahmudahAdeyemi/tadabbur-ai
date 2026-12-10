import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "../auth/AuthContext";

/** Only lets signed-in users through; everyone else goes to the login page. */
export function RequireAuth() {
  const { user, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) return <p className="page muted">Loading…</p>;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  return <Outlet />;
}

/** Sends already signed-in users away from the landing/login/sign-up pages. */
export function RedirectIfAuthenticated() {
  const { user, isLoading } = useAuth();
  if (isLoading) return <p className="page muted">Loading…</p>;
  if (user) return <Navigate to="/app" replace />;
  return <Outlet />;
}
