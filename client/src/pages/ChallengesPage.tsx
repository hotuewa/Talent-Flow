import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api, errorMessage } from "../api/client";
import type { ChallengeResponse, Paginated } from "../api/types";
import { Alert, Badge, Card, PageLoader, Select, StatusBadge } from "../components/ui";

const difficultyColor: Record<string, string> = { Junior: "sky", Mid: "indigo", Senior: "rose" };

export default function ChallengesPage() {
  const [data, setData] = useState<Paginated<ChallengeResponse> | null>(null);
  const [difficulty, setDifficulty] = useState("");
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setLoading(true);
    const q = new URLSearchParams({ page: String(page), pageSize: "12" });
    if (difficulty) q.set("difficulty", difficulty);
    api
      .get<Paginated<ChallengeResponse>>(`/challenges?${q}`)
      .then(setData)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [difficulty, page]);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Otwarte zadania</h1>
          <p className="text-sm text-slate-500">Rozwiązuj wyzwania od firm i pokaż, co potrafisz.</p>
        </div>
        <div className="w-48">
          <Select
            value={difficulty}
            onChange={(e) => {
              setPage(1);
              setDifficulty(e.target.value);
            }}
          >
            <option value="">Wszystkie poziomy</option>
            <option value="Junior">Junior</option>
            <option value="Mid">Mid</option>
            <option value="Senior">Senior</option>
          </Select>
        </div>
      </div>

      {error && <Alert>{error}</Alert>}
      {loading ? (
        <PageLoader />
      ) : !data || data.items.length === 0 ? (
        <Card className="text-center text-slate-500">Brak opublikowanych zadań.</Card>
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((c) => (
              <Link key={c.id} to={`/challenges/${c.id}`}>
                <Card className="h-full transition hover:-translate-y-0.5 hover:shadow-md">
                  <div className="flex items-center justify-between">
                    <Badge color={difficultyColor[c.difficulty] ?? "slate"}>{c.difficulty}</Badge>
                    <StatusBadge status={c.status} />
                  </div>
                  <h3 className="mt-3 line-clamp-2 text-lg font-semibold text-slate-900">{c.title}</h3>
                  <p className="mt-1 text-sm text-slate-500">{c.companyName}</p>
                  <p className="mt-3 line-clamp-3 text-sm text-slate-600">{c.description}</p>
                  {c.skills.length > 0 && (
                    <div className="mt-4 flex flex-wrap gap-1.5">
                      {c.skills.slice(0, 4).map((s) => (
                        <Badge key={s.skillId}>{s.name}</Badge>
                      ))}
                    </div>
                  )}
                </Card>
              </Link>
            ))}
          </div>

          {data.totalPages > 1 && (
            <div className="flex items-center justify-center gap-4 pt-2 text-sm">
              <button
                className="rounded-lg px-3 py-1.5 font-medium text-slate-600 disabled:opacity-40"
                disabled={page <= 1}
                onClick={() => setPage((p) => p - 1)}
              >
                ← Poprzednia
              </button>
              <span className="text-slate-500">
                Strona {data.page} z {data.totalPages}
              </span>
              <button
                className="rounded-lg px-3 py-1.5 font-medium text-slate-600 disabled:opacity-40"
                disabled={page >= data.totalPages}
                onClick={() => setPage((p) => p + 1)}
              >
                Następna →
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
}
