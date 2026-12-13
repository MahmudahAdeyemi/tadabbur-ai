import { createBrowserRouter, Navigate } from "react-router";
import { BookmarksPage } from "../pages/BookmarksPage";
import { DashboardPage } from "../pages/DashboardPage";
import { HifzSetupPage } from "../pages/HifzSetupPage";
import { ListenPage } from "../pages/ListenPage";
import { RevisePage } from "../pages/RevisePage";
import { RevisePageSession } from "../pages/RevisePageSession";
import { SurahReaderPage } from "../pages/SurahReaderPage";
import { JournalPage } from "../pages/JournalPage";
import { OnboardingPage } from "../pages/OnboardingPage";
import { SessionPage } from "../pages/SessionPage";
import { TopicStudyPage } from "../pages/TopicStudyPage";
import { LandingPage } from "../pages/LandingPage";
import { LoginPage } from "../pages/LoginPage";
import { MemorisePage } from "../pages/MemorisePage";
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
          { path: "onboarding", element: <OnboardingPage /> },
          { path: "session", element: <SessionPage /> },
          { path: "read", element: <ReadPage /> },
          { path: "read/:surah", element: <SurahReaderPage /> },
          { path: "reflections", element: <JournalPage /> },
          { path: "topics", element: <TopicStudyPage /> },
          { path: "memorise", element: <MemorisePage /> },
          { path: "hifz/setup", element: <HifzSetupPage /> },
          { path: "revise", element: <RevisePage /> },
          { path: "revise/:page", element: <RevisePageSession /> },
          { path: "listen", element: <ListenPage /> },
          { path: "bookmarks", element: <BookmarksPage /> },
        ],
      },
    ],
  },
  { path: "*", element: <Navigate to="/" replace /> },
]);
