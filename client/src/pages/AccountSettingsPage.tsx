import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api, errorMessage } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { useToast } from "../lib/toast";
import type { ConsentState } from "../api/types";
import { Button, Card, Field, Input } from "../components/ui";

export default function AccountSettingsPage() {
  const { logout } = useAuth();
  const { push } = useToast();
  const navigate = useNavigate();

  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [consents, setConsents] = useState<ConsentState[]>([]);
  const [deletePassword, setDeletePassword] = useState("");

  useEffect(() => {
    api.get<ConsentState[]>("/account/consents").then(setConsents).catch(() => {});
  }, []);

  const changePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await api.patch("/account/password", { currentPassword, newPassword });
      push("Hasło zmienione.", "success");
      setCurrentPassword("");
      setNewPassword("");
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  const marketing = consents.find((c) => c.type === "Marketing")?.granted ?? false;
  const toggleMarketing = async () => {
    try {
      await api.put("/account/consents", { type: "Marketing", granted: !marketing });
      setConsents(await api.get<ConsentState[]>("/account/consents"));
      push("Zgody zaktualizowane.", "success");
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  const exportData = async () => {
    try {
      const data = await api.get<unknown>("/account/export");
      const blob = new Blob([JSON.stringify(data, null, 2)], { type: "application/json" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "talentflow-moje-dane.json";
      a.click();
      URL.revokeObjectURL(url);
      push("Dane wyeksportowane.", "success");
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  const deleteAccount = async () => {
    if (!confirm("Na pewno usunąć konto? Dane zostaną zanonimizowane.")) return;
    try {
      await api.del("/account", { password: deletePassword });
      push("Konto usunięte.", "success");
      await logout();
      navigate("/");
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <h1 className="text-2xl font-bold text-slate-900">Ustawienia konta</h1>

      <Card>
        <h2 className="text-lg font-bold text-slate-900">Zmiana hasła</h2>
        <form onSubmit={changePassword} className="mt-4 space-y-4">
          <Field label="Obecne hasło">
            <Input type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} required />
          </Field>
          <Field label="Nowe hasło (min. 12 znaków)">
            <Input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} required minLength={12} />
          </Field>
          <Button type="submit">Zmień hasło</Button>
        </form>
      </Card>

      <Card>
        <h2 className="text-lg font-bold text-slate-900">Zgody (RODO)</h2>
        <div className="mt-4 space-y-2 text-sm">
          {consents.map((c) => (
            <div key={c.type} className="flex items-center justify-between rounded-lg bg-slate-50 px-3 py-2">
              <span>{c.type}</span>
              <span className={c.granted ? "text-emerald-600" : "text-slate-400"}>
                {c.granted ? "udzielona" : "brak"}
              </span>
            </div>
          ))}
          <label className="flex items-center gap-2 pt-2">
            <input type="checkbox" checked={marketing} onChange={toggleMarketing} />
            Zgoda marketingowa
          </label>
        </div>
      </Card>

      <Card>
        <h2 className="text-lg font-bold text-slate-900">Twoje dane (RODO)</h2>
        <p className="mt-1 text-sm text-slate-500">Pobierz kopię wszystkich swoich danych w formacie JSON.</p>
        <Button variant="secondary" className="mt-4" onClick={exportData}>
          Eksportuj moje dane
        </Button>
      </Card>

      <Card className="border-rose-200">
        <h2 className="text-lg font-bold text-rose-700">Strefa niebezpieczna</h2>
        <p className="mt-1 text-sm text-slate-500">Usunięcie konta anonimizuje dane osobowe i unieważnia sesje.</p>
        <div className="mt-4 flex flex-wrap items-end gap-3">
          <div className="w-64">
            <Field label="Potwierdź hasłem">
              <Input type="password" value={deletePassword} onChange={(e) => setDeletePassword(e.target.value)} />
            </Field>
          </div>
          <Button variant="danger" onClick={deleteAccount} disabled={!deletePassword}>
            Usuń konto
          </Button>
        </div>
      </Card>
    </div>
  );
}
