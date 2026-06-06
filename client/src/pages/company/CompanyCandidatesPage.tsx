import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api, errorMessage } from "../../api/client";
import type { CandidateListItem, Paginated, SkillResponse } from "../../api/types";
import { Alert, Badge, Card, PageLoader, Select } from "../../components/ui";

export default function CompanyCandidatesPage() {
  const [data, setData] = useState<Paginated<CandidateListItem> | null>(null);
  const [skills, setSkills] = useState<SkillResponse[]>([]);
  const [skillId, setSkillId] = useState("");
  const [openOnly, setOpenOnly] = useState(true);
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.get<SkillResponse[]>("/skills").then(setSkills).catch(() => {});
  }, []);

  useEffect(() => {
    setLoading(true);
    const q = new URLSearchParams({ page: String(page), pageSize: "12" });
    if (openOnly) q.set("openToWork", "true");
    if (skillId) q.set("skillId", skillId);
    api
      .get<Paginated<CandidateListItem>>(`/candidates?${q}`)
      .then(setData)
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [skillId, openOnly, page]);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Znajdź perełki</h1>
        <p className="text-sm text-slate-500">Przeglądaj publiczne profile kandydatów.</p>
      </div>

      <div className="flex flex-wrap items-center gap-4">
        <div className="w-56">
          <Select value={skillId} onChange={(e) => { setPage(1); setSkillId(e.target.value); }}>
            <option value="">Dowolna umiejętność</option>
            {skills.map((s) => (
              <option key={s.id} value={s.id}>{s.name}</option>
            ))}
          </Select>
        </div>
        <label className="flex items-center gap-2 text-sm font-medium text-slate-700">
          <input type="checkbox" checked={openOnly} onChange={(e) => { setPage(1); setOpenOnly(e.target.checked); }} />
          Tylko otwarci na pracę
        </label>
      </div>

      {error && <Alert>{error}</Alert>}
      {loading ? (
        <PageLoader />
      ) : !data || data.items.length === 0 ? (
        <Card className="text-center text-slate-500">Brak kandydatów spełniających kryteria.</Card>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {data.items.map((c) => (
            <Link key={c.userId} to={`/candidates/${c.userId}`}>
              <Card className="h-full transition hover:-translate-y-0.5 hover:shadow-md">
                <div className="flex items-center justify-between">
                  <span className="grid h-10 w-10 place-items-center rounded-full bg-indigo-100 font-bold text-indigo-700">
                    {(c.headline ?? "K").charAt(0).toUpperCase()}
                  </span>
                  {c.isOpenToWork && <Badge color="emerald">Open to work</Badge>}
                </div>
                <h3 className="mt-3 line-clamp-1 font-semibold text-slate-900">{c.headline ?? "Kandydat"}</h3>
                <p className="mt-1 text-sm text-slate-500">
                  {c.locationCity ?? "—"} · {c.yearsOfExperience} lat doświadczenia
                </p>
              </Card>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
