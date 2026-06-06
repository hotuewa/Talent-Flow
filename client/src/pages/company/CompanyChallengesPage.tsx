import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api, errorMessage } from "../../api/client";
import { useToast } from "../../lib/toast";
import type { ChallengeResponse } from "../../api/types";
import { Alert, Badge, Button, Card, Field, Input, PageLoader, Select, StatusBadge, Textarea } from "../../components/ui";

export default function CompanyChallengesPage() {
  const { push } = useToast();
  const [items, setItems] = useState<ChallengeResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [showForm, setShowForm] = useState(false);

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [difficulty, setDifficulty] = useState("Mid");
  const [creating, setCreating] = useState(false);

  const load = () => {
    setLoading(true);
    api
      .get<ChallengeResponse[]>("/companies/me/challenges")
      .then(setItems)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  };

  useEffect(load, []);

  const create = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreating(true);
    try {
      await api.post("/challenges", { title, description, difficulty, deadline: null });
      push("Zadanie utworzone (Draft).", "success");
      setTitle("");
      setDescription("");
      setShowForm(false);
      load();
    } catch (err) {
      push(errorMessage(err), "error");
    } finally {
      setCreating(false);
    }
  };

  const action = async (fn: () => Promise<unknown>, ok: string) => {
    try {
      await fn();
      push(ok, "success");
      load();
    } catch (err) {
      push(errorMessage(err), "error");
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Panel firmy</h1>
          <p className="text-sm text-slate-500">Zarządzaj swoimi zadaniami i zgłoszeniami.</p>
        </div>
        <Button onClick={() => setShowForm((s) => !s)}>{showForm ? "Anuluj" : "+ Nowe zadanie"}</Button>
      </div>

      {showForm && (
        <Card>
          <h2 className="text-lg font-bold text-slate-900">Nowe zadanie</h2>
          <form onSubmit={create} className="mt-4 space-y-4">
            <Field label="Tytuł">
              <Input value={title} onChange={(e) => setTitle(e.target.value)} required minLength={3} />
            </Field>
            <Field label="Opis">
              <Textarea rows={4} value={description} onChange={(e) => setDescription(e.target.value)} required />
            </Field>
            <Field label="Poziom">
              <Select value={difficulty} onChange={(e) => setDifficulty(e.target.value)}>
                <option value="Junior">Junior</option>
                <option value="Mid">Mid</option>
                <option value="Senior">Senior</option>
              </Select>
            </Field>
            <Button type="submit" loading={creating}>
              Utwórz
            </Button>
          </form>
        </Card>
      )}

      {error && <Alert>{error}</Alert>}
      {loading ? (
        <PageLoader />
      ) : items.length === 0 ? (
        <Card className="text-center text-slate-500">Nie masz jeszcze żadnych zadań.</Card>
      ) : (
        <div className="space-y-3">
          {items.map((c) => (
            <Card key={c.id} className="flex flex-wrap items-center justify-between gap-4">
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="font-semibold text-slate-900">{c.title}</h3>
                  <StatusBadge status={c.status} />
                  <Badge color="indigo">{c.difficulty}</Badge>
                </div>
                <p className="mt-1 line-clamp-1 text-sm text-slate-500">{c.description}</p>
              </div>
              <div className="flex flex-wrap gap-2">
                <Link to={`/company/challenges/${c.id}/submissions`}>
                  <Button variant="secondary">Zgłoszenia</Button>
                </Link>
                {c.status === "Draft" && (
                  <Button onClick={() => action(() => api.post(`/challenges/${c.id}/publish`), "Opublikowano.")}>
                    Publikuj
                  </Button>
                )}
                {c.status === "Published" && (
                  <Button
                    variant="secondary"
                    onClick={() => action(() => api.post(`/challenges/${c.id}/close`), "Zamknięto.")}
                  >
                    Zamknij
                  </Button>
                )}
                <Button variant="danger" onClick={() => action(() => api.del(`/challenges/${c.id}`), "Usunięto / zarchiwizowano.")}>
                  Usuń
                </Button>
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
