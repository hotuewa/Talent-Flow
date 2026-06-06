import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router-dom";
import "./index.css";
import { AuthProvider } from "./auth/AuthContext";
import { ToastProvider } from "./lib/toast";
import Layout from "./components/Layout";
import ProtectedRoute from "./components/ProtectedRoute";
import HomePage from "./pages/HomePage";
import LoginPage from "./pages/LoginPage";
import RegisterPage from "./pages/RegisterPage";
import ChallengesPage from "./pages/ChallengesPage";
import ChallengeDetailPage from "./pages/ChallengeDetailPage";
import PlansPage from "./pages/PlansPage";
import CompanyChallengesPage from "./pages/company/CompanyChallengesPage";
import ChallengeSubmissionsPage from "./pages/company/ChallengeSubmissionsPage";
import CompanyCandidatesPage from "./pages/company/CompanyCandidatesPage";
import CompanyTeamPage from "./pages/company/CompanyTeamPage";
import BillingPage from "./pages/company/BillingPage";
import MySubmissionsPage from "./pages/candidate/MySubmissionsPage";
import CandidateProfilePage from "./pages/candidate/CandidateProfilePage";
import CandidatePublicProfilePage from "./pages/CandidatePublicProfilePage";
import AccountSettingsPage from "./pages/AccountSettingsPage";
import AcceptInvitationPage from "./pages/AcceptInvitationPage";

const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      { path: "/", element: <HomePage /> },
      { path: "/login", element: <LoginPage /> },
      { path: "/register", element: <RegisterPage /> },
      { path: "/plans", element: <PlansPage /> },
      { path: "/accept-invitation", element: <AcceptInvitationPage /> },
      {
        path: "/account",
        element: (
          <ProtectedRoute>
            <AccountSettingsPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/candidates/:userId",
        element: (
          <ProtectedRoute>
            <CandidatePublicProfilePage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/challenges",
        element: (
          <ProtectedRoute>
            <ChallengesPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/challenges/:id",
        element: (
          <ProtectedRoute>
            <ChallengeDetailPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/my/submissions",
        element: (
          <ProtectedRoute role="Candidate">
            <MySubmissionsPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/my/profile",
        element: (
          <ProtectedRoute role="Candidate">
            <CandidateProfilePage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/company/challenges",
        element: (
          <ProtectedRoute role="Company">
            <CompanyChallengesPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/company/challenges/:challengeId/submissions",
        element: (
          <ProtectedRoute role="Company">
            <ChallengeSubmissionsPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/company/candidates",
        element: (
          <ProtectedRoute role="Company">
            <CompanyCandidatesPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/company/team",
        element: (
          <ProtectedRoute role="Company">
            <CompanyTeamPage />
          </ProtectedRoute>
        ),
      },
      {
        path: "/company/billing",
        element: (
          <ProtectedRoute role="Company">
            <BillingPage />
          </ProtectedRoute>
        ),
      },
      { path: "*", element: <HomePage /> },
    ],
  },
]);

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ToastProvider>
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    </ToastProvider>
  </StrictMode>,
);
