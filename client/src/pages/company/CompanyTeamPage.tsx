import { useEffect, useState } from "react";
import { api, errorMessage } from "../../api/client";
import { useToast } from "../../lib/toast";
import type { CompanyMember } from "../../api/types";
import { Alert, Badge, Button, Card, Field, Input, PageLoader, Select } from "../../components/ui";

const roleColor: Record<string, string> = { Owner: "indigo", Admin: "amber", Recruiter: "sky" };

export default function CompanyTeamPage() {
  const { push } = useToast();
  const [members, setMembers] = useState<CompanyMember[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [email, setEmail] = useState("");
  const [role, setRole] = useState("Recruiter");
  const [inviting, setInviting] = useState(false);

  const load = () => {
    setLoading(true);
    api
      .get<CompanyMember[]>("/companies/me/members")
      .then(setMembers)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  };
  useEffect(load, []);

  const invite = async (e: React.FormEvent) => {
    e.preventDefault();
    setInviting(true);
    try {
      await api.post("/companies/me/invitations", { email, role });
      push("Zaproszenie wysłane (link trafia na e-mail).", "success");
      setEmail("");
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setInviting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Zespół firmy</h1>
        <p className="text-sm text-slate-500">Zarządzaj rekruterami i zaproszeniami.</p>
      </div>

      <Card>
        <h2 className="text-lg font-bold text-slate-900">Zaproś rekrutera</h2>
        <form onSubmit={invite} className="mt-4 grid gap-3 sm:grid-cols-[1fr_180px_auto] sm:items-end">
          <Field label="E-mail">
            <Input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </Field>
          <Field label="Rola">
            <Select value={role} onChange={(e) => setRole(e.target.value)}>
              <option value="Recruiter">Recruiter</option>
              <option value="Admin">Admin</option>
            </Select>
          </Field>
          <Button type="submit" loading={inviting}>Wyślij zaproszenie</Button>
        </form>
      </Card>

      {error && <Alert>{error}</Alert>}
      {loading ? (
        <PageLoader />
      ) : (
        <Card>
          <h2 className="text-lg font-bold text-slate-900">Członkowie ({members.length})</h2>
          <div className="mt-4 divide-y divide-slate-100">
            {members.map((m) => (
              <div key={m.userId} className="flex items-center justify-between py-3">
                <div>
                  <p className="font-medium text-slate-900">{m.firstName} {m.lastName}</p>
                  <p className="text-sm text-slate-500">{m.email}</p>
                </div>
                <Badge color={roleColor[m.role] ?? "slate"}>{m.role}</Badge>
              </div>
            ))}
          </div>
        </Card>
      )}
    </div>
  );
}
