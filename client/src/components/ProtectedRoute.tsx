import { Navigate, useLocation } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";
import { Alert, PageLoader } from "./ui";
import type { ReactNode } from "react";

export default function ProtectedRoute({ children, role }: { children: ReactNode; role?: string }) {
  const { user, loading } = useAuth();
  const location = useLocation();

  if (loading) return <PageLoader />;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;

  if (role && !user.roles.includes(role)) {
    return (
      <div className="mx-auto max-w-lg">
        <Alert type="error">Ta sekcja jest dostępna tylko dla roli: {role}.</Alert>
      </div>
    );
  }

  return <>{children}</>;
}
