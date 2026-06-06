import { useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { api, errorMessage } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { useToast } from "../lib/toast";
import { Alert, Button, Card } from "../components/ui";

export default function AcceptInvitationPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const { user, refreshUser } = useAuth();
  const { push } = useToast();
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);

  const accept = async () => {
    setLoading(true);
    try {
      await api.post("/invitations/accept", { token });
      await refreshUser();
      push("Dołączono do firmy! Zaloguj się ponownie, by odświeżyć uprawnienia.", "success");
      navigate("/company/challenges");
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="mx-auto max-w-md">
      <Card>
        <h1 className="text-2xl font-bold text-slate-900">Zaproszenie do firmy</h1>
        {!token ? (
          <Alert>Brak tokenu zaproszenia w linku.</Alert>
        ) : !user ? (
          <div className="mt-4 space-y-3">
            <Alert type="info">Zaloguj się na konto z zaproszonym adresem e-mail, aby przyjąć zaproszenie.</Alert>
            <Link to="/login"><Button>Zaloguj się</Button></Link>
          </div>
        ) : (
          <div className="mt-4 space-y-3">
            <p className="text-sm text-slate-600">Przyjmujesz zaproszenie jako <strong>{user.email}</strong>.</p>
            <Button onClick={accept} loading={loading}>Przyjmij zaproszenie</Button>
          </div>
        )}
      </Card>
    </div>
  );
}
