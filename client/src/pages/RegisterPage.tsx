import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";
import { api, errorMessage } from "../api/client";
import { useToast } from "../lib/toast";
import { Alert, Button, Card, Field, Input, cn } from "../components/ui";
import type { ConsentInput } from "../api/types";

type Role = "candidate" | "company";

export default function RegisterPage() {
  const { login } = useAuth();
  const { push } = useToast();
  const navigate = useNavigate();

  const [role, setRole] = useState<Role>("candidate");
  const [form, setForm] = useState({
    email: "", password: "", firstName: "", lastName: "", dateOfBirth: "", companyName: "",
  });
  const [privacy, setPrivacy] = useState(false);
  const [tos, setTos] = useState(false);
  const [marketing, setMarketing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const set = (k: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    const consents: ConsentInput[] = [
      { type: "Privacy", granted: privacy },
      { type: "TermsOfService", granted: tos },
      { type: "Marketing", granted: marketing },
    ];
    const base = {
      email: form.email, password: form.password, firstName: form.firstName,
      lastName: form.lastName, dateOfBirth: form.dateOfBirth, consents,
    };
    try {
      if (role === "company") {
        await api.post("/auth/register/company", { ...base, companyName: form.companyName });
      } else {
        await api.post("/auth/register/candidate", base);
      }
      const user = await login(form.email, form.password);
      push("Konto utworzone — witamy!", "success");
      navigate(user.roles.includes("Company") ? "/company/challenges" : "/challenges");
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="mx-auto max-w-lg">
      <Card>
        <h1 className="text-2xl font-bold text-slate-900">Załóż konto</h1>

        <div className="mt-4 grid grid-cols-2 gap-2 rounded-xl bg-slate-100 p-1">
          {(["candidate", "company"] as Role[]).map((r) => (
            <button
              key={r}
              type="button"
              onClick={() => setRole(r)}
              className={cn(
                "rounded-lg py-2 text-sm font-semibold transition",
                role === r ? "bg-white text-indigo-700 shadow" : "text-slate-500",
              )}
            >
              {r === "candidate" ? "Kandydat" : "Firma"}
            </button>
          ))}
        </div>

        <form onSubmit={submit} className="mt-6 space-y-4">
          {error && <Alert>{error}</Alert>}
          <div className="grid grid-cols-2 gap-4">
            <Field label="Imię">
              <Input value={form.firstName} onChange={set("firstName")} required />
            </Field>
            <Field label="Nazwisko">
              <Input value={form.lastName} onChange={set("lastName")} required />
            </Field>
          </div>
          {role === "company" && (
            <Field label="Nazwa firmy">
              <Input value={form.companyName} onChange={set("companyName")} required />
            </Field>
          )}
          <Field label="E-mail">
            <Input type="email" value={form.email} onChange={set("email")} required />
          </Field>
          <Field label="Hasło (min. 12 znaków)">
            <Input type="password" value={form.password} onChange={set("password")} required minLength={12} />
          </Field>
          <Field label="Data urodzenia (wymagane ukończone 16 lat)">
            <Input type="date" value={form.dateOfBirth} onChange={set("dateOfBirth")} required />
          </Field>

          <div className="space-y-2 rounded-lg bg-slate-50 p-3 text-sm">
            <label className="flex items-start gap-2">
              <input type="checkbox" className="mt-0.5" checked={privacy} onChange={(e) => setPrivacy(e.target.checked)} />
              <span>Akceptuję <strong>Politykę prywatności</strong> (wymagane)</span>
            </label>
            <label className="flex items-start gap-2">
              <input type="checkbox" className="mt-0.5" checked={tos} onChange={(e) => setTos(e.target.checked)} />
              <span>Akceptuję <strong>Regulamin</strong> (wymagane)</span>
            </label>
            <label className="flex items-start gap-2">
              <input type="checkbox" className="mt-0.5" checked={marketing} onChange={(e) => setMarketing(e.target.checked)} />
              <span>Zgoda marketingowa (opcjonalnie)</span>
            </label>
          </div>

          <Button type="submit" className="w-full" loading={loading} disabled={!privacy || !tos}>
            Utwórz konto
          </Button>
        </form>

        <p className="mt-4 text-center text-sm text-slate-500">
          Masz już konto?{" "}
          <Link to="/login" className="font-semibold text-indigo-600 hover:underline">
            Zaloguj się
          </Link>
        </p>
      </Card>
    </div>
  );
}
