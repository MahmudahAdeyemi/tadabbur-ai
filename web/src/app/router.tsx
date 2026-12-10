import { createBrowserRouter, Navigate } from "react-router";
import { DashboardPage } from "../pages/DashboardPage";
import { LandingPage } from "../pages/LandingPage";
import { LoginPage } from "../pages/LoginPage";
import { ReadPage } from "../pages/ReadPage";
import { RegisterPage } from "../pages/RegisterPage";
import { AppLayout } from "./AppLayout";
import { RedirectIfAuthenticated, RequireAuth } from "./RequireAuth";

export const router = createBrowserRouter([
  // Landing page is open to everyone (it adapts if you're signed in)
  { path: "/", element: <LandingPage /> },
  {
    // Login and sign-up (signed-in users are sent to /app)
    element: <RedirectIfAuthenticated />,
    children: [
      { path: "/login", element: <LoginPage /> },
      { path: "/register", element: <RegisterPage /> },
    ],
  },
  {
    // Signed-in pages
    path: "/app",
    element: <RequireAuth />,
    children: [
      {
        element: <AppLayout />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: "read", element: <ReadPage /> },
        ],
      },
    ],
  },
  { path: "*", element: <Navigate to="/" replace /> },
]);
